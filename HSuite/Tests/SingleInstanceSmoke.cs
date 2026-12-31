using H.Core;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Security.AccessControl;
using System.Security.Principal;

internal static class SingleInstanceSmoke
{
    static void Assert(bool value,string label){if(!value)throw new Exception("Instance QA: "+label);Console.WriteLine("PASS "+label);}
    static string Key()=>"qa-"+Guid.NewGuid().ToString("N");
    static string RaceName(string key,string suffix)=>@"Local\HSuite.InstanceQA."+key+"."+suffix;
    internal static int Probe(string key,string mode)
    {
        if(!Regex.IsMatch(key,@"\Aqa-[0-9a-f]{32}\z")||mode is not ("normal" or "restart" or "crash" or "race"))return 99;
        if(mode=="race")
        {
            using var ready=Semaphore.OpenExisting(RaceName(key,"ready"));
            using var start=EventWaitHandle.OpenExisting(RaceName(key,"start"));
            using var release=EventWaitHandle.OpenExisting(RaceName(key,"release"));
            ready.Release();
            if(!start.WaitOne(20000))return 98;
            using var race=SingleInstance.TryEnter(key);
            if(race==null)return 11;
            return release.WaitOne(20000)?10:98;
        }
        if(mode=="restart"){using var ready=EventWaitHandle.OpenExisting(RaceName(key,"restart-ready"));ready.Set();}
        using var gate=SingleInstance.TryEnter(key,signalExisting:mode!="restart",waitForExitMilliseconds:mode=="restart"?10000:0);
        if(gate==null)return 11;
        if(mode=="crash")Environment.Exit(10); // deliberate synthetic abrupt process exit
        return 10;
    }
    static Process Child(string key,string mode)
    {
        var exe=Environment.ProcessPath??throw new InvalidOperationException();
        var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true};
        if(Path.GetFileName(exe).Equals("dotnet.exe",StringComparison.OrdinalIgnoreCase))
            info.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        foreach(var arg in new[]{"--single-instance-probe",key,mode})info.ArgumentList.Add(arg);
        return Process.Start(info)??throw new InvalidOperationException("Missing probe process");
    }
    static int Finish(Process process)
    {
        if(!process.WaitForExit(20000)){try{process.Kill();}catch(InvalidOperationException){}throw new TimeoutException("Instance probe timed out");}
        return process.ExitCode;
    }
    internal static void Run()
    {
        var invalidKey=Key();
        using(var identity=WindowsIdentity.GetCurrent())
        {
            var sid=identity.User!;
            var insecure=new EventWaitHandleSecurity();
            insecure.SetOwner(sid);insecure.SetAccessRuleProtection(true,false);
            insecure.AddAccessRule(new EventWaitHandleAccessRule(sid,EventWaitHandleRights.FullControl,AccessControlType.Allow));
            insecure.AddAccessRule(new EventWaitHandleAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid,null),EventWaitHandleRights.Modify,AccessControlType.Allow));
            using var planted=EventWaitHandleAcl.Create(false,EventResetMode.AutoReset,@"Local\HSuite.Instance.v1."+sid.Value+"."+invalidKey+".wake",out _,insecure);
            Assert(SingleInstance.TryEnter(invalidKey,out var refused)==null&&refused==SingleInstance.Registration.Unavailable&&!planted.WaitOne(0),"unexpected ACL rejected without signaling precreated object");
        }
        var sameKey=Key();
        using(var owner=SingleInstance.TryEnter(sameKey)??throw new Exception("Primary not acquired"))
        using(var activated=new ManualResetEventSlim(false))
        {
            Assert(SingleInstance.CanPrepareReplacement(sameKey),"replacement can validate same-account existing gate");
            Assert(!SingleInstance.CanPrepareReplacement(Key()),"absent replacement gate rejected");
            // Reentrant acquisitions on the same UI thread must still be rejected.
            Assert(SingleInstance.TryEnter(sameKey)==null,"same process and UI thread cannot open a second window of one type");
            owner.Listen(()=>activated.Set());
            Assert(activated.Wait(TimeSpan.FromSeconds(3)),"wake before UI listener registration is retained");
            activated.Reset();
            using(var second=Child(sameKey,"normal"))
                Assert(Finish(second)==11,"actual second process exits without becoming primary");
            Assert(activated.Wait(TimeSpan.FromSeconds(3)),"second process requested activation");
            using var independent=SingleInstance.TryEnter(Key());
            Assert(independent!=null,"distinct window mode independently available");
        }
        using(var reopened=Child(sameKey,"normal"))Assert(Finish(reopened)==10,"normal exit releases instance for relaunch");
        var crash=Key();
        using(var process=Child(crash,"crash"))Assert(Finish(process)==10,"synthetic abrupt exit");
        using(var reopened=Child(crash,"normal"))Assert(Finish(reopened)==10,"process exit permits recovery");
        var restart=Key();
        using(var restartReady=new EventWaitHandle(false,EventResetMode.ManualReset,RaceName(restart,"restart-ready")))
        using(var existing=SingleInstance.TryEnter(restart)??throw new Exception("Restart primary not acquired"))
        using(var pending=Child(restart,"restart"))
        {
            Assert(restartReady.WaitOne(10000),"restart child reached the ownership attempt");
            Assert(!pending.WaitForExit(400),"restart child cannot enter while original owns lock");
            existing.Dispose();
            Assert(Finish(pending)==10,"restart child enters only after orderly release");
        }

        // Cold race: eight actual processes synchronize before competing.
        var raceKey=Key();const int count=8;
        using var ready=new Semaphore(0,count,RaceName(raceKey,"ready"));
        using var start=new EventWaitHandle(false,EventResetMode.ManualReset,RaceName(raceKey,"start"));
        using var release=new EventWaitHandle(false,EventResetMode.ManualReset,RaceName(raceKey,"release"));
        var children=new List<Process>();
        try
        {
            for(int i=0;i<count;i++)children.Add(Child(raceKey,"race"));
            for(int i=0;i<count;i++)if(!ready.WaitOne(20000))throw new TimeoutException("Cold race readiness");
            start.Set();
            var elapsed=Stopwatch.StartNew();
            while(children.Count(p=>p.HasExited)<count-1 && elapsed.Elapsed<TimeSpan.FromSeconds(15))Thread.Sleep(20);
            var exited=children.Where(p=>p.HasExited).ToArray();
            Assert(exited.Length==count-1&&exited.All(p=>p.ExitCode==11),"cold race: only one primary among eight concurrent processes");
            var winner=children.Single(p=>!p.HasExited);
            release.Set();
            Assert(Finish(winner)==10,"cold-race winner released cleanly");
        }
        finally
        {
            start.Set();release.Set();
            foreach(var child in children){if(!child.WaitForExit(2000))try{child.Kill();}catch(InvalidOperationException){}child.Dispose();}
        }
    }
}
