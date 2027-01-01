using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace H.Center;

internal static class TrustedFileExchangeSmoke{
    internal static async Task Run(ReconnectGrant grant){
        static void Check(bool ok,string name){if(!ok)throw new IOException("Trusted exchange: "+name);}
        Check(!TrustedFileExchange.Allowed(grant,grant.Device,true),"default off");
        Check(TrustedFileExchange.ChangeMode(grant,true,false,true)==null,"local approval required");
        Check(TrustedFileExchange.ChangeMode(grant,true,true,false)==null,"active network required");
        var full=TrustedFileExchange.ChangeMode(grant,true,true,true)!;
        Check(full.Generation!=grant.Generation&&TrustedFileExchange.Allowed(full,full.Device,true),"new generation");
        Check(!TrustedFileExchange.Allowed(full,null,true),"no paired device");
        Check(!TrustedFileExchange.Allowed(full,"wrong",true),"unknown device");
        Check(!TrustedFileExchange.Allowed(full,full.Device,false),"revoked or disconnected");
        var revoked=TrustedFileExchange.ChangeMode(full,false,true,false)!;
        Check(!revoked.FullFilesApproved&&revoked.Generation!=full.Generation,"revoke");
        foreach(var bad in new[]{"../x.txt","CON","COM¹.txt","x:stream",".part","x.part","a/b","NUL.txt"})
            Check(!TrustedFileExchange.ValidName(bad),"unsafe name");
        var folder=Directory.CreateTempSubdirectory("hsuite-trusted-exchange-smoke-");
        var inbox=Path.Combine(folder.FullName,"Inbox");var outbox=Path.Combine(folder.FullName,"Outbox");
        Directory.CreateDirectory(inbox);Directory.CreateDirectory(outbox);
        try{
            var test=new TrustedFileExchange(inbox,outbox);var bytes=new byte[]{1,2,3,4,5};
            Check(await test.Receive("new.txt",bytes.Length,new MemoryStream(bytes),()=>true,null,default),"receive success");
            Check(File.ReadAllBytes(Path.Combine(inbox,"new.txt")).SequenceEqual(bytes),"exact receive bytes");
            Check(!await test.Receive("new.txt",bytes.Length,new MemoryStream(bytes),()=>true,null,default),"no overwrite");
            Check(!await test.Receive("bad.txt",bytes.Length+1,new MemoryStream(bytes),()=>true,null,default),"short body rejected");
            Check(!await test.Receive("../outside.txt",bytes.Length,new MemoryStream(bytes),()=>true,null,default),"no arbitrary path");
            Check(!await test.Receive("big.txt",268435457,new MemoryStream(bytes),()=>true,null,default),"size bounded");
            Check(!await test.Receive("revoked.txt",bytes.Length,new MemoryStream(bytes),()=>false,null,default),"revoked upload");
            Check(Directory.GetFiles(inbox).Length==1,"staging cleaned");
            File.WriteAllBytes(Path.Combine(outbox,"send.txt"),bytes);
            var entries=test.List(()=>true);Check(entries.Length==1,"only explicit outbox entry");
            using(var stream=test.Open(entries[0].Id,()=>true)){
                Check(stream!=null,"open pinned source");using var ms=new MemoryStream();
                await stream!.CopyToAsync(ms);Check(ms.ToArray().SequenceEqual(bytes),"exact source bytes");
            }
            Check(test.Open(entries[0].Id+1,()=>true)==null,"unknown opaque id");
            Check(test.Open(entries[0].Id,()=>false)==null,"revoked receive");
            File.WriteAllBytes(Path.Combine(outbox,"send.txt"),new byte[]{2,3,4,5,6,7});
            Check(test.Open(entries[0].Id,()=>true)==null,"stale identity and size check");
            Check(test.List(()=>false).Length==0,"revoked list");
        }finally{
            // Only the test-owned files and directories, never an arbitrary path.
            File.Delete(Path.Combine(inbox,"new.txt"));
            File.Delete(Path.Combine(outbox,"send.txt"));
            Directory.Delete(inbox);Directory.Delete(outbox);Directory.Delete(folder.FullName);
        }
    }
}