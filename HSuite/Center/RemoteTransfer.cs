using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using H.Core;

namespace H.Center;

// All paths stay on the PC. A session is an immutable list of verified ordinary
// local files; the phone supplies only an integer ID. Opening read-only with
// FileShare.Read locks against concurrent writes/deletion during transfer.
internal static class RemoteTransfer
{
    internal static bool OrdinaryLocal(string path)
    {
        if(!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\",StringComparison.Ordinal))return false;
        string root=Path.GetPathRoot(path)!;
        if(!root.EndsWith(@":\",StringComparison.Ordinal)||new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable))return false;
        if((File.GetAttributes(path)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)return false;
        for(var dir=Path.GetDirectoryName(path);dir!=null&&!dir.Equals(root,StringComparison.OrdinalIgnoreCase);dir=Path.GetDirectoryName(dir))
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return false;
        return true;
    }

    internal static ManagedDownloadEntry[] Snapshot(IEnumerable<ManagedDownloadEntry> candidates)
    {
        var result=new List<ManagedDownloadEntry>();
        foreach(var entry in ManagedDownloadPipe.Clean(candidates))
        {
            try{
                string path=Path.GetFullPath(entry.LocalPath);
                if(!path.Equals(entry.LocalPath,StringComparison.OrdinalIgnoreCase)||!OrdinaryLocal(path))continue;
                var info=new FileInfo(path);
                if(info.Exists&&info.Length==entry.Size&&(entry.LastWriteUtcTicks==0||info.LastWriteTimeUtc.Ticks==entry.LastWriteUtcTicks))
                    result.Add(entry with {LastWriteUtcTicks=info.LastWriteTimeUtc.Ticks});
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){}
        }
        return result.ToArray();
    }

    internal static ManagedDownloadEntry[] Selected(IEnumerable<string> paths)
    {
        var result=new List<ManagedDownloadEntry>();
        foreach(var candidate in paths.Take(ManagedDownloadPipe.MaxEntries)){
            try{
                if(!Path.IsPathFullyQualified(candidate))continue;
                var path=Path.GetFullPath(candidate);
                if(!OrdinaryLocal(path))continue;
                var e=new ManagedDownloadEntry(Path.GetFileName(path),new FileInfo(path).Length,path);
                if(ManagedDownloadPipe.ValidEntry(e))result.Add(e);
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){}
        }
        return Snapshot(result);
    }

    internal static FileStream? Open(ManagedDownloadEntry entry)
    {
        try{
            if(!ManagedDownloadPipe.ValidEntry(entry)||!OrdinaryLocal(entry.LocalPath))return null;
            var stream=new FileStream(entry.LocalPath,FileMode.Open,FileAccess.Read,FileShare.Read,65536,
                FileOptions.Asynchronous|FileOptions.SequentialScan);
            if(stream.Length==entry.Size&&entry.LastWriteUtcTicks!=0&&File.GetLastWriteTimeUtc(entry.LocalPath).Ticks==entry.LastWriteUtcTicks)return stream;
            stream.Dispose();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){}
        return null;
    }
}