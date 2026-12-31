using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;

namespace H.Core;

/// <summary>One interactive instance for a fixed product identity, Windows user and session.
/// The only signal is "show the existing window". No commands or argument payload are accepted.</summary>
public sealed class SingleInstance : IDisposable
{
    static readonly object reservationsLock=new();
    static readonly HashSet<string> reservations=new(StringComparer.Ordinal);
    readonly string name;
    readonly Mutex mutex;
    readonly EventWaitHandle wake;
    readonly int ownerThread=Environment.CurrentManagedThreadId;
    RegisteredWaitHandle? listener;
    int disposed;
    SingleInstance(string name,Mutex mutex,EventWaitHandle wake){this.name=name;this.mutex=mutex;this.wake=wake;}

    public enum Registration { Unavailable, Existing, Primary }
    public static SingleInstance? TryEnter(string appId,bool signalExisting=true,int waitForExitMilliseconds=0)=>TryEnter(appId,out _,signalExisting,waitForExitMilliseconds);
    public static SingleInstance? TryEnter(string appId,out Registration result,bool signalExisting=true,int waitForExitMilliseconds=0)
    {
        result=Registration.Unavailable;
        if(!Regex.IsMatch(appId,@"\A[a-z0-9-]{1,64}\z") || waitForExitMilliseconds is <0 or >30000)
            throw new ArgumentException("Invalid local instance key.");
        using var identity=WindowsIdentity.GetCurrent();
        var sid=identity.User??throw new InvalidOperationException("Windows account unavailable.");
        // Local\ scopes the object to the interactive session. Both objects have
        // an explicit protected DACL for this account; no public listener exists.
        string name=@"Local\HSuite.Instance.v1."+sid.Value+"."+appId;
        var eventSecurity=new EventWaitHandleSecurity();
        eventSecurity.SetOwner(sid);
        eventSecurity.SetAccessRuleProtection(true,false);
        eventSecurity.AddAccessRule(new EventWaitHandleAccessRule(sid,EventWaitHandleRights.FullControl,AccessControlType.Allow));
        var mutexSecurity=new MutexSecurity();
        mutexSecurity.SetOwner(sid);
        mutexSecurity.SetAccessRuleProtection(true,false);
        mutexSecurity.AddAccessRule(new MutexAccessRule(sid,MutexRights.FullControl,AccessControlType.Allow));
        EventWaitHandle? signal=null;
        Mutex? gate=null;
        bool owns=false,reserved=false,transferred=false;
        try
        {
            // Keep the wake handle open before competing for ownership so a signal
            // arriving before window initialization is retained.
            signal=EventWaitHandleAcl.Create(false,EventResetMode.AutoReset,name+".wake",out _,eventSecurity);
            if(!ValidSecurity(signal.GetAccessControl(),sid))return null;
            lock(reservationsLock)reserved=reservations.Add(name);
            // Windows mutexes are recursive on the owning thread. Prevent another
            // window of the same type within this process independently.
            if(!reserved){if(signalExisting)signal.Set();result=Registration.Existing;return null;}
            gate=MutexAcl.Create(false,name+".lock",out _,mutexSecurity);
            if(!ValidSecurity(gate.GetAccessControl(),sid))return null;
            owns=Acquire(gate,waitForExitMilliseconds);
            if(!owns && signalExisting)
            {
                signal.Set();
                // The previous process might have exited immediately after the initial test.
                owns=Acquire(gate,750);
            }
            if(!owns){result=Registration.Existing;return null;}
            var owner=new SingleInstance(name,gate,signal);
            result=Registration.Primary;
            transferred=true;
            gate=null;signal=null; // ownership transferred to caller
            return owner;
        }
        catch(Exception ex) when(ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException or System.IO.IOException)
        {
            // An inaccessible or conflicting named object must not lead to a second instance.
            System.Diagnostics.Trace.TraceWarning("Single-instance registration unavailable: "+ex.GetType().Name);
            return null;
        }
        finally
        {
            if(owns && gate!=null)gate.ReleaseMutex();
            gate?.Dispose();signal?.Dispose();
            if(reserved&&!transferred)lock(reservationsLock)reservations.Remove(name);
        }
    }
    static bool ValidSecurity(ObjectSecurity security,SecurityIdentifier sid)
    {
        if(!security.AreAccessRulesProtected || !Equals(security.GetOwner(typeof(SecurityIdentifier)),sid) ||
           security is not CommonObjectSecurity common)return false;
        var rules=common.GetAccessRules(true,true,typeof(SecurityIdentifier)).Cast<AccessRule>().ToArray();
        return rules.Length>0 && rules.All(rule=>Equals(rule.IdentityReference,sid)&&rule.AccessControlType==AccessControlType.Allow&&!rule.IsInherited);
    }

    // A replacement can prepare while the old process is still running. Opening and
    // validating both named objects proves current-account/session access, not readiness.
    public static bool CanPrepareReplacement(string appId)
    {
        if(!Regex.IsMatch(appId,@"\A[a-z0-9-]{1,64}\z"))return false;
        try
        {
            using var identity=WindowsIdentity.GetCurrent();var sid=identity.User;
            if(sid==null)return false;
            string name=@"Local\HSuite.Instance.v1."+sid.Value+"."+appId;
            using var signal=EventWaitHandleAcl.OpenExisting(name+".wake",EventWaitHandleRights.ReadPermissions|EventWaitHandleRights.Modify);
            using var gate=MutexAcl.OpenExisting(name+".lock",MutexRights.ReadPermissions|MutexRights.Synchronize);
            return ValidSecurity(signal.GetAccessControl(),sid)&&ValidSecurity(gate.GetAccessControl(),sid);
        }
        catch(Exception ex) when(ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException or System.IO.IOException){return false;}
    }

    static bool Acquire(Mutex gate,int milliseconds)
    {
        try{return gate.WaitOne(milliseconds);}
        catch(AbandonedMutexException){return true;}
    }

    // Invoke uses a worker thread. The caller posts the action to its UI dispatcher.
    public void Listen(Action activate)
    {
        ArgumentNullException.ThrowIfNull(activate);
        if(Volatile.Read(ref disposed)!=0)throw new ObjectDisposedException(nameof(SingleInstance));
        if(listener!=null)throw new InvalidOperationException("Activation listener already registered.");
        listener=ThreadPool.RegisterWaitForSingleObject(wake,(_,_)=>{
            if(Volatile.Read(ref disposed)!=0)return;
            try{activate();}
            catch(Exception ex){System.Diagnostics.Trace.TraceWarning("Activation failed: "+ex.GetType().Name);}
        },null,Timeout.Infinite,false);
    }

    public void Dispose()
    {
        if(Volatile.Read(ref disposed)!=0)return;
        if(Environment.CurrentManagedThreadId!=ownerThread)throw new InvalidOperationException("Release the instance on its owning thread.");
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        listener?.Unregister(null);
        try{lock(reservationsLock){mutex.ReleaseMutex();reservations.Remove(name);}}
        finally{mutex.Dispose();wake.Dispose();}
    }
}
