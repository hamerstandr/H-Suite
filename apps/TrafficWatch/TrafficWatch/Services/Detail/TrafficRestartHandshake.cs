using System;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using H.Core;
namespace TrafficWatch.Services.Detail;

// A nonce and two account/session-local events are only for the user-initiated
// elevation restart. No arguments, permissions or arbitrary controls travel here.
internal sealed class TrafficRestartHandshake : IDisposable
{
    readonly EventWaitHandle ready,commit;
    internal string Nonce { get; }=Guid.NewGuid().ToString("N");
    static string Prefix(SecurityIdentifier sid,string nonce)=>@"Local\HSuite.TrafficRestart.v1."+sid.Value+"."+nonce;
    static EventWaitHandleSecurity Security(SecurityIdentifier sid){
        var security=new EventWaitHandleSecurity();
        security.SetOwner(sid);security.SetAccessRuleProtection(true,false);
        security.AddAccessRule(new EventWaitHandleAccessRule(sid,EventWaitHandleRights.FullControl,AccessControlType.Allow));
        return security;
    }
    internal TrafficRestartHandshake(){
        using var id=WindowsIdentity.GetCurrent();var sid=id.User??throw new InvalidOperationException();
        string prefix=Prefix(sid,Nonce);
        ready=EventWaitHandleAcl.Create(false,EventResetMode.ManualReset,prefix+".ready",out bool r,Security(sid));
        try{
            commit=EventWaitHandleAcl.Create(false,EventResetMode.ManualReset,prefix+".commit",out bool c,Security(sid));
            if(!r||!c){commit.Dispose();throw new InvalidOperationException("Restart nonce collision");}
        }catch{ready.Dispose();throw;}
    }
    internal bool WaitReady()=>ready.WaitOne(10000);
    internal void Commit()=>commit.Set();
    internal static bool PrepareChild(string nonce)
    {
        if(!Guid.TryParseExact(nonce,"N",out _))return false;
        try{
            using var id=WindowsIdentity.GetCurrent();var sid=id.User;if(sid==null)return false;
            var name=Prefix(sid,nonce);
            using var ready=EventWaitHandleAcl.OpenExisting(name+".ready",EventWaitHandleRights.Modify|EventWaitHandleRights.ReadPermissions);
            using var commit=EventWaitHandleAcl.OpenExisting(name+".commit",EventWaitHandleRights.Synchronize|EventWaitHandleRights.ReadPermissions);
            static bool Own(EventWaitHandle handle,SecurityIdentifier sid){
                var acl=handle.GetAccessControl();
                var rules=acl.GetAccessRules(true,true,typeof(SecurityIdentifier));
                if(!acl.AreAccessRulesProtected||!Equals(acl.GetOwner(typeof(SecurityIdentifier)),sid)||rules.Count==0)return false;
                foreach(AccessRule rule in rules)if(!Equals(rule.IdentityReference,sid)||rule.AccessControlType!=AccessControlType.Allow||rule.IsInherited)return false;
                return true;
            }
            if(!Own(ready,sid)||!Own(commit,sid)||!SingleInstance.CanPrepareReplacement("traffic"))return false;
            ready.Set();
            return commit.WaitOne(20000);
        }catch(Exception ex) when(ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException or System.IO.IOException){return false;}
    }
    public void Dispose(){ready.Dispose();commit.Dispose();}
}
