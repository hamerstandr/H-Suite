using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using H.Core;

namespace DownloadManagerH.Models;

// One durable pending intent, local to this application profile. Recovery only
// repairs the existing matching history row, never moves another file.
internal static class DownloadRenameJournal
{
    sealed record Pending(DownloadCenterEntry Original,string Name);
    static string Journal=>DownloadManager.SaveFilePath+".rename-pending.json";
    static void Retire()=>File.Move(Journal,Journal+".resolved",true);
    static bool At(DownloadItem item,DownloadCenterEntry original,string name)=>
        item.Status==DownloadStatus.Completed&&item.FileName==name&&item.TotalBytes==original.Size&&
        item.DownloadedBytes==original.Received&&Path.IsPathFullyQualified(item.SavePath)&&
        string.Equals(Path.GetFullPath(Path.Combine(item.SavePath,name)),Path.Combine(Path.GetDirectoryName(original.LocalPath!)!,name),StringComparison.OrdinalIgnoreCase);
    static bool Verified(DownloadCenterEntry row){using var handle=DownloadCenterFile.OpenVerified(row);return handle!=null;}
    internal static void Recover(DownloadManager manager)
    {
        try{
            if(!File.Exists(Journal))return;
            if((File.GetAttributes(Journal)&FileAttributes.ReparsePoint)!=0||new FileInfo(Journal).Length>8192)return;
            var pending=JsonSerializer.Deserialize<Pending>(File.ReadAllText(Journal));
            if(pending?.Original==null||pending.Original.LocalPath==null||pending.Original.Identity==null||
                !DownloadCenterFile.ValidRename(pending.Original.Name,pending.Name))return;
            var old=pending.Original;
            var rows=manager.Downloads.Where(item=>At(item,old,old.Name)||At(item,old,pending.Name)).ToArray();
            if(rows.Length!=1||manager.IsRunning(rows[0]))return;
            var row=rows[0];
            string target=Path.Combine(Path.GetDirectoryName(old.LocalPath)!,pending.Name);
            var moved=DownloadCenterFile.Describe(old with{Name=pending.Name},target);
            bool oldVerified=Verified(old);
            bool newVerified=moved!=null&&moved.Identity==old.Identity&&moved.LastWriteTicks==old.LastWriteTicks;
            if(oldVerified==newVerified)return;
            row.FileName=oldVerified?old.Name:pending.Name;
            manager.SaveDownloads();manager.UpdateDownload(row);Retire();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or JsonException or NotSupportedException){
            System.Diagnostics.Trace.TraceWarning("Pending download rename recovery needs review; no file moved.");
        }
    }
    internal static string? Rename(DownloadManager manager,DownloadItem item,DownloadCenterEntry old,string name)
    {
        try{
            if(File.Exists(Journal)){Recover(manager);return File.Exists(Journal)?"rename-recovery":"stale-row";}
            // A failed or interrupted write prevents a new rename; user files
            // remain untouched until the exact persisted intent is durable.
            using(var file=new FileStream(Journal,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(file,new Pending(old,name));file.Flush(true);
            }
            string? error=DownloadCenterFile.RenameVerified(old,name,out var actual);
            if(error!=null){
                if(error!="rename-recovery"&&Verified(old))Retire();
                return error;
            }
            if(actual==null)return "rename-recovery";
            item.FileName=actual.Name;
            try{manager.SaveDownloads();manager.UpdateDownload(item);Retire();return null;}
            catch(Exception e) when(e is not OutOfMemoryException){
                // Roll back only the very same verified file with no overwrite.
                if(DownloadCenterFile.RenameVerified(actual,old.Name,out _) == null){
                    item.FileName=old.Name;
                    try{manager.SaveDownloads();manager.UpdateDownload(item);Retire();}catch(Exception ex) when(ex is not OutOfMemoryException){}
                    return "rename-failed";
                }
                // The user file is still present at the verified renamed path.
                // Retain intent for restart recovery; never delete either name.
                try{manager.SaveDownloads();manager.UpdateDownload(item);Retire();return null;}catch(Exception ex) when(ex is not OutOfMemoryException){}
                return "rename-recovery";
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or JsonException or NotSupportedException){return "rename-recovery";}
    }
}
