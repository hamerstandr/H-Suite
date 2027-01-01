using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using H.Core;

namespace DownloadManagerH.Windows;

// Native IFileOperation requests recycling only (FOFX_RECYCLEONDELETE).
// All COM parameters carry their actual interface IID; passing generic
// IUnknown in place of IShellItem can corrupt native dispatch and crash.
public static class RecycleDownload
{
    const uint RecycleOperation=0x00080000;
    const uint RecycleIfPossible=0x80;
    const uint FileSystemPath=0x80058000;
    const int Abort=unchecked((int)0x80004004);
    [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItem
    {
        [PreserveSig]int BindToHandler(IntPtr bind,ref Guid handler,ref Guid iid,out IntPtr result);
        [PreserveSig]int GetParent(out IShellItem parent);
        [PreserveSig]int GetDisplayName(uint kind,out IntPtr name);
        [PreserveSig]int GetAttributes(uint mask,out uint attributes);
        [PreserveSig]int Compare(IShellItem other,uint hint,out int order);
    }
    [ComImport,ComVisible(true),Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IFileOperationProgressSink
    {
        [PreserveSig]int StartOperations();
        [PreserveSig]int FinishOperations(int result);
        [PreserveSig]int PreRenameItem(uint flags,IShellItem item,[MarshalAs(UnmanagedType.LPWStr)]string name);
        [PreserveSig]int PostRenameItem(uint flags,IShellItem item,[MarshalAs(UnmanagedType.LPWStr)]string name,int result,IShellItem? created);
        [PreserveSig]int PreMoveItem(uint flags,IShellItem item,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name);
        [PreserveSig]int PostMoveItem(uint flags,IShellItem item,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name,int result,IShellItem? created);
        [PreserveSig]int PreCopyItem(uint flags,IShellItem item,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name);
        [PreserveSig]int PostCopyItem(uint flags,IShellItem item,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name,int result,IShellItem? created);
        [PreserveSig]int PreDeleteItem(uint flags,IShellItem item);
        [PreserveSig]int PostDeleteItem(uint flags,IShellItem item,int result,IShellItem? created);
        [PreserveSig]int PreNewItem(uint flags,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name);
        [PreserveSig]int PostNewItem(uint flags,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name,[MarshalAs(UnmanagedType.LPWStr)]string template,uint attributes,int result,IShellItem? created);
        [PreserveSig]int UpdateProgress(uint total,uint completed);
        [PreserveSig]int ResetTimer();
        [PreserveSig]int PauseTimer();
        [PreserveSig]int ResumeTimer();
    }
    [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation
    {
        void Advise(IFileOperationProgressSink sink,out uint cookie);void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)]string text);
        void SetProgressDialog(IntPtr dialog);void SetProperties(IntPtr properties);void SetOwnerWindow(IntPtr hwnd);
        void ApplyPropertiesToItem(IShellItem item);void ApplyPropertiesToItems(IntPtr items);
        void RenameItem(IShellItem item,[MarshalAs(UnmanagedType.LPWStr)]string name,IFileOperationProgressSink sink);
        void RenameItems(IntPtr items,[MarshalAs(UnmanagedType.LPWStr)]string name);
        void MoveItem(IShellItem item,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name,IFileOperationProgressSink sink);void MoveItems(IntPtr items,IShellItem dest);
        void CopyItem(IShellItem item,IShellItem dest,[MarshalAs(UnmanagedType.LPWStr)]string name,IFileOperationProgressSink sink);void CopyItems(IntPtr items,IShellItem dest);
        void DeleteItem(IShellItem item,IFileOperationProgressSink sink);
        void DeleteItems(IntPtr items);
        void NewItem(IShellItem dest,uint attributes,[MarshalAs(UnmanagedType.LPWStr)]string name,[MarshalAs(UnmanagedType.LPWStr)]string template,IFileOperationProgressSink sink);
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IShellItem item);

    // The progress sink vetoes an operation without the recycle flag or exact
    // freshly verified item. PostDeleteItem's new item must identify a recycled
    // item, not merely a disappearing source file.
    [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
    public sealed class RecycleSink(DownloadCenterEntry entry,CancellationToken token,Func<bool> enabled):IFileOperationProgressSink
    {
        internal bool Recycled;
        private bool preAuthorized;
        public int StartOperations()=>0;
        public int FinishOperations(int result)=>0;
        public int PreRenameItem(uint f,IShellItem i,string n)=>Abort;
        public int PostRenameItem(uint f,IShellItem i,string n,int r,IShellItem? c)=>Abort;
        public int PreMoveItem(uint f,IShellItem i,IShellItem d,string n)=>Abort;
        public int PostMoveItem(uint f,IShellItem i,IShellItem d,string n,int r,IShellItem? c)=>Abort;
        public int PreCopyItem(uint f,IShellItem i,IShellItem d,string n)=>Abort;
        public int PostCopyItem(uint f,IShellItem i,IShellItem d,string n,int r,IShellItem? c)=>Abort;
        public int PreDeleteItem(uint flags,IShellItem item)
        {
            IntPtr name=IntPtr.Zero;
            try{
                if(token.IsCancellationRequested||!enabled()||(flags&RecycleIfPossible)==0||
                    item.GetDisplayName(FileSystemPath,out name)!=0||name==IntPtr.Zero||
                    !string.Equals(Marshal.PtrToStringUni(name),entry.LocalPath,StringComparison.OrdinalIgnoreCase))return Abort;
                using var identity=DownloadCenterFile.OpenVerified(entry);
                preAuthorized=identity!=null;
                return preAuthorized?0:Abort;
            }catch(Exception e) when(e is COMException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException){return Abort;}
            finally{if(name!=IntPtr.Zero)Marshal.FreeCoTaskMem(name);}
        }
        public int PostDeleteItem(uint flags,IShellItem item,int result,IShellItem? created)
        {
            // Shell can return a nonzero success HRESULT (observed 0x00270008)
            // for a genuinely recycled item. Require preauthorization, the recycle
            // flag, success severity, and the returned Recycle Bin item.
            Recycled=preAuthorized&&result>=0&&(flags&RecycleIfPossible)!=0&&created!=null;
            return Recycled?0:Abort;
        }
        public int PreNewItem(uint f,IShellItem d,string n)=>Abort;
        public int PostNewItem(uint f,IShellItem d,string n,string t,uint a,int r,IShellItem? c)=>Abort;
        public int UpdateProgress(uint t,uint c)=>0;
        public int ResetTimer()=>0;
        public int PauseTimer()=>0;
        public int ResumeTimer()=>0;
    }
    internal static bool MoveToBin(DownloadCenterEntry entry,CancellationToken token,Func<bool> enabled)
    {
        using(var check=DownloadCenterFile.OpenVerified(entry)){if(check==null)return false;}
        object? shell=null;IShellItem? source=null;string stage="initialize";
        try{
            if(token.IsCancellationRequested||!enabled()||!OperatingSystem.IsWindowsVersionAtLeast(6,2))return false;
            shell=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"),true)!)!;
            var operation=(IFileOperation)shell;
            stage="flags";
            // Explicit recycle, undo record, silent progress, no error UI,
            // stop on error. Never automatically answer Yes to shell dialogs.
            operation.SetOperationFlags(RecycleOperation|0x20000000|0x0040|0x0004|0x0400|0x00100000|0x2000|0x1000);
            stage="source";
            Guid iid=new("43826D1E-E718-42EE-BC55-A1E261C37BFE");
            SHCreateItemFromParsingName(entry.LocalPath!,IntPtr.Zero,ref iid,out source);
            var sink=new RecycleSink(entry,token,enabled);
            stage="queue";operation.DeleteItem(source,sink);
            using(var check=DownloadCenterFile.OpenVerified(entry)){if(check==null)return false;}
            if(token.IsCancellationRequested||!enabled())return false;
            stage="perform";operation.PerformOperations();
            operation.GetAnyOperationsAborted(out bool aborted);
            bool success=!aborted&&sink.Recycled&&!File.Exists(entry.LocalPath);
            GC.KeepAlive(sink);
            if(!success)System.Diagnostics.Trace.TraceWarning("Recycle not confirmed by Windows.");
            return success;
        }catch(Exception e) when(e is COMException or InvalidCastException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){
            System.Diagnostics.Trace.TraceWarning("Recycle failed at {0}: 0x{1:X8}",stage,e.HResult);return false;
        }
        finally{if(source!=null&&Marshal.IsComObject(source))Marshal.FinalReleaseComObject(source);if(shell!=null&&Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell);}
    }
}
