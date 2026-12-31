using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TrafficWatch.Services.Detail;

internal static class Program
{
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    [STAThread] private static int Main(string[] args)
    {
        if(args.Contains("--fixture-child"))
        {
            var app=new Application();
            var window=new Window{Title="Disposable local process QA",Width=260,Height=140,Content=new TextBlock{Text="Temporary QA fixture. No user files are open."}};
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(25)};
            timer.Tick+=(_,_)=>{timer.Stop();window.Close();};timer.Start();
            return app.Run(window);
        }
        try
        {
            PureTests();
            using var principal=WindowsIdentity.GetCurrent();
            using var self=Process.GetCurrentProcess();
            if(new WindowsPrincipal(principal).IsInRole(WindowsBuiltInRole.Administrator)||self.SessionId==0)
            {
                Console.WriteLine("SKIP real GUI child controls: current process is elevated or non-interactive; policy correctly requires an ordinary user.");
                return 0;
            }
            ActualChild(LocalCloseMode.Graceful);
            ActualChild(LocalCloseMode.Force);
            Console.WriteLine("PASS graceful and force single-target operations only on two launched disposable fixtures");
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    private static void PureTests()
    {
        var f=new ProcessSafetyFacts(true,true,true,true,true,true,true,true,true,true,true);
        Check(LocalProcessControl.SafetyAllowed(f),"ordinary policy");
        foreach(var denied in new[]{f with{Identity=false},f with{CurrentStandardUser=false},f with{SameOwner=false},f with{SameSession=false},
            f with{NotElevated=false},f with{NotUiAccess=false},f with{NotCritical=false},f with{NotProtected=false},f with{NotService=false},
            f with{ApprovedImage=false},f with{VisibleWindow=false}})
            Check(!LocalProcessControl.SafetyAllowed(denied),"unverified policy accepted");
        Check(LocalProcessControl.ApprovedImage(@"C:\UserApps\DemoEditor.exe",@"C:\Windows","Ordinary editor"),"ordinary path");
        foreach(var p in new[]{@"C:\Windows\explorer.exe",@"C:\Windows\System32\svchost.exe",@"C:\Apps\TrafficWatch.exe",@"C:\Apps\npcap.exe",
            @"C:\Apps\MsMpEng.exe",@"C:\Program Files\Security Product\Agent.exe",@"\\server\share\demo.exe",@"foo.exe",@"C:\Apps\sample.dll"})
            Check(!LocalProcessControl.ApprovedImage(p,@"C:\Windows"),"restricted image "+p);
        Check(!LocalProcessControl.ApprovedImage(@"C:\Apps\Example.exe",@"C:\Windows","Endpoint security"),"restricted metadata");
        var now=DateTime.UtcNow;var start=now.AddSeconds(-1);var id=new TrafficProcessIdentity(1234,start.AddSeconds(-1).ToFileTimeUtc(),@"C:\UserApps\Demo.exe");
        Check(LocalProcessControl.EvidenceAllows(id,start,now.AddMilliseconds(-100),now),"fresh identity evidence");
        Check(!LocalProcessControl.EvidenceAllows(id with{CreatedFileTime=now.ToFileTimeUtc()},start,now.AddMilliseconds(-100),now),"reused PID");
        Check(!LocalProcessControl.EvidenceAllows(id,start,now.AddSeconds(-2),now),"stale socket evidence");
        Check(!LocalProcessControl.EvidenceAllows(id,start,now.AddSeconds(1),now),"clock discontinuity");
        Check(!LocalProcessControl.EvidenceAllows(id,start.AddSeconds(-6),now,now),"stale sample");
        Check(!id.Matches(id with{CreatedFileTime=id.CreatedFileTime+1}),"PID creation identity");
        Check(!id.Matches(id with{ImagePath=@"C:\Other\Demo.exe"}),"different image");
        Check(!LocalProcessControl.Assess(null).Allowed,"unknown row");
        Check(!LocalProcessControl.Execute(id,LocalCloseMode.Force,false).Allowed,"explicit confirmation");
        Check(!LocalProcessControl.Assess(new TrafficProcessIdentity(Environment.ProcessId,id.CreatedFileTime,id.ImagePath)).Allowed,"self deny");
        Console.WriteLine("PASS fail-closed policy matrix, protected paths/metadata, stale/reused process evidence, identity and no-confirmation rejection");
    }
    private static void ActualChild(LocalCloseMode mode)
    {
        var exe=Environment.ProcessPath??throw new Exception("fixture path absent");
        Check(string.Equals(Path.GetFileNameWithoutExtension(exe),"LocalProcessControlFixture",StringComparison.OrdinalIgnoreCase),"Refuse to launch unknown executable");
        using var child=Process.Start(new ProcessStartInfo(exe,"--fixture-child"){UseShellExecute=false})??throw new Exception("child absent");
        try
        {
            var watch=Stopwatch.StartNew();while(watch.Elapsed<TimeSpan.FromSeconds(12)&&!child.HasExited){child.Refresh();if(child.MainWindowHandle!=IntPtr.Zero)break;Thread.Sleep(100);}
            child.Refresh();
            if(child.HasExited||child.MainWindowHandle==IntPtr.Zero)
            {
                if(Environment.GetEnvironmentVariable("CI")=="true"){Console.WriteLine("SKIP fixture window unavailable on CI desktop");return;}
                throw new Exception("No disposable visible child window");
            }
            var id=LocalProcessControl.Capture(child.Id)??throw new Exception("Cannot capture child identity");
            Check(id.Pid==child.Id && id.Pid!=Environment.ProcessId && string.Equals(id.ImagePath,exe,StringComparison.OrdinalIgnoreCase),"Refuse non-fixture target");
            Check(!LocalProcessControl.Execute(id with{CreatedFileTime=id.CreatedFileTime+1},mode,true).Allowed&&!child.HasExited,"stale request touched child");
            Check(!LocalProcessControl.Execute(id,mode,false).Allowed&&!child.HasExited,"unconfirmed request touched child");
            var assessment=LocalProcessControl.Assess(id);
            Check(assessment.Allowed,"Disposable ordinary child denied: "+assessment.Message);
            var action=LocalProcessControl.Execute(id,mode,true);
            Check(action.Allowed,"Confirmed action failed: "+action.Message);
            Check(child.WaitForExit(10000),"Disposable child did not exit");
            Console.WriteLine("PASS "+mode+" on exact disposable PID+creation identity, refusal before confirmation and stale ID rejection");
        }
        finally { if(!child.HasExited){child.CloseMainWindow();child.WaitForExit(5000);} }
    }
}
