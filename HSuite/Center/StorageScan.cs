using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace H.Center;

internal sealed class DiskNode(string path, bool directory, DiskNode? parent)
{
    public string FullPath { get; }=path;
    public string Name => Path.GetFileName(FullPath) is { Length: >0 } name ? name : FullPath;
    public bool Folder { get; }=directory;
    public string Kind => Folder ? "پوشه" : "فایل";
    public DiskNode? Parent { get; }=parent;
    public long Bytes {get;set;}
    public List<DiskNode> Children {get;}=new();
    public string Size => Format(Bytes);
    public static string Format(long n)
    {
        int i=0;double size=n;
        while(size>=1024 && i<4){size/=1024;i++;}
        return $"{size:0.##} {new[]{"B","KiB","MiB","GiB","TiB"}[i]}";
    }
}

internal static class StorageScan
{
    internal sealed record Snapshot(DiskNode Root,int Files,int Skipped,bool Limited);
    internal static Snapshot Read(string path,CancellationToken token,IProgress<int>? progress=null,int limit=50000)
    {
        string full=Path.GetFullPath(path);
        if(full.StartsWith(@"\\",StringComparison.Ordinal) || new DriveInfo(Path.GetPathRoot(full)!).DriveType==DriveType.Network)
            throw new ArgumentException("Choose a local disk or folder.");
        var root=new DiskNode(full,true,null);
        int seen=0,skipped=0,files=0;
        bool limited=false;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        bool Safe(string folder)
        {
            for(var d=new DirectoryInfo(folder);d!=null;d=d.Parent){
                token.ThrowIfCancellationRequested();
                if((d.Attributes & FileAttributes.ReparsePoint)!=0)return false;
            }
            return true;
        }
        void Visit(DiskNode dir,int depth)
        {
            token.ThrowIfCancellationRequested();
            try{
                if(depth>=48 || !Safe(dir.FullPath)){skipped++;return;}
                foreach(var info in new DirectoryInfo(dir.FullPath).EnumerateFileSystemInfos()){
                    token.ThrowIfCancellationRequested();
                    if(++seen>limit || clock.Elapsed.TotalSeconds>45){limited=true;break;}
                    if(seen%512==0)progress?.Report(seen);
                    try{
                        if((info.Attributes & FileAttributes.ReparsePoint)!=0){skipped++;continue;}
                        var node=new DiskNode(info.FullName,info is DirectoryInfo,dir);
                        if(info is FileInfo file){node.Bytes=file.Length;files++;}
                        else Visit(node,depth+1);
                        dir.Children.Add(node);
                        dir.Bytes=node.Bytes>long.MaxValue-dir.Bytes?long.MaxValue:dir.Bytes+node.Bytes;
                        if(limited)break;
                    }catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){skipped++;}
                }
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){skipped++;}
        }
        Visit(root,0);
        token.ThrowIfCancellationRequested();
        return new(root,files,skipped,limited);
    }

    internal static IEnumerable<DiskNode> Files(DiskNode node)
    {
        foreach(var child in node.Children){
            if(!child.Folder)yield return child;
            else foreach(var file in Files(child))yield return file;
        }
    }
}
