using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using H.Core;

namespace H.Center;

// Only the installed suite's fixed DownloadManager executable; never takes
// a path, arguments or executable name from the phone. An authenticated full
// grant can request the existing service to start if unavailable. No Run key,
// scheduled task, router/firewall or elevation changes.
internal sealed class TrustedDownloadService
{
    long lastAttempt=-60000;
    internal async Task<DownloadCenterReply?> ListAfterStart(Func<bool> allowed,CancellationToken ct)
    {
        if(!allowed()||ct.IsCancellationRequested)return null;
        long now=Environment.TickCount64,previous=Interlocked.Read(ref lastAttempt);
        if(now-previous<60000||Interlocked.CompareExchange(ref lastAttempt,now,previous)!=previous)return null;
        try{
            var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,".."));
            var folder=Path.Combine(root,"Downloads");
            var executable=Path.Combine(folder,"DownloadManagerH.exe");
            if(!File.Exists(executable)||new[]{root,folder,executable}.Any(path=>(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0))return null;
            var processes=Process.GetProcessesByName("DownloadManagerH");
            bool running=processes.Length!=0;foreach(var process in processes)process.Dispose();
            if(!running){
                if(!allowed()||ct.IsCancellationRequested)return null;
                using var started=Process.Start(new ProcessStartInfo(executable){UseShellExecute=false,WorkingDirectory=folder,WindowStyle=ProcessWindowStyle.Minimized});
            }
            // List is read-only and safe to retry. Mutating commands are never
            // retried after a broken pipe: they may already have been applied.
            for(int i=0;i<3;i++){
                await Task.Delay(1200,ct);
                if(!allowed()||ct.IsCancellationRequested)return null;
                var reply=await DownloadCenterPipe.SendAsync(new("list"),ct);
                if(reply is {Ok:true,Entries:not null})return reply;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception or OperationCanceledException){
            return null;
        }
        return null;
    }
}
