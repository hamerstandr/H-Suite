using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace TrafficWatch.Services.Detail;

// This contract is deliberately local-only. No service, network endpoint or IPC receives a process action.
internal sealed record TrafficProcessIdentity(int Pid, long CreatedFileTime, string ImagePath)
{
    public string Name => Path.GetFileNameWithoutExtension(ImagePath);
    internal bool Matches(TrafficProcessIdentity other) => Pid == other.Pid && CreatedFileTime == other.CreatedFileTime &&
        string.Equals(ImagePath, other.ImagePath, StringComparison.OrdinalIgnoreCase);
}
internal enum LocalCloseMode { Graceful, Force }
internal readonly record struct ProcessActionResult(bool Allowed, string Message);
internal readonly record struct ProcessSafetyFacts(bool Identity, bool CurrentStandardUser, bool SameOwner, bool SameSession,
    bool NotElevated, bool NotUiAccess, bool NotCritical, bool NotProtected, bool NotService, bool ApprovedImage, bool VisibleWindow);

internal static class LocalProcessControl
{
    private const uint Query = 0x1000, Synchronize = 0x100000, Terminate = 0x0001, WaitTimeout = 258;
    private const uint TokenQuery = 0x0008, NoProtection = 0xFFFFFFFE;
    private const uint ScManagerEnumerate = 4, ServiceWin32 = 0x30, ServiceStateAll = 3;
    private const uint WmClose = 0x0010;
    private static readonly string[] ProtectedWords = {
        "trafficwatch", "npcap", "winpcap", "dumpcap", "wireshark", "npf", "security", "antivirus", "anti-virus",
        "defender", "firewall", "endpoint", "malware", "crowdstrike", "falcon", "sentinel", "sophos", "kaspersky",
        "eset", "avast", "mcafee", "norton", "bitdefender", "fortinet", "forticlient", "symantec", "trendmicro",
        "trend micro", "cylance", "msmpeng", "mpcmdrun", "senseir", "securityhealth", "wscsvc", "capture",
        "processhacker", "process explorer", "procexp", "taskmgr", "system informer"
    };
    // Read-only identity capture used by the background traffic sampler, not by arbitrary UI PIDs.
    internal static TrafficProcessIdentity? Capture(int pid)
    {
        if (pid <= 4) return null;
        try { using var h = OpenProcess(Query | Synchronize, false, pid); return Identity(h, pid); }
        catch { return null; }
    }
    internal static bool ApprovedImage(string path, string windowsFolder, string metadata = "")
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(windowsFolder) ||
                !Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal)) return false;
            string full = Path.GetFullPath(path), windows = Path.GetFullPath(windowsFolder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (full.StartsWith(windows, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(full), ".exe", StringComparison.OrdinalIgnoreCase)) return false;
            string name = Path.GetFileNameWithoutExtension(full);
            if (new[]{"system","idle","services","lsass","wininit","winlogon","csrss","smss","svchost","dwm","explorer","rpcss",
                "sihost","fontdrvhost","audiodg","conhost","taskhostw","registry","msdtc","h.center","h.browserhost","powershell","pwsh","cmd","wscript","cscript","rundll32"}.Contains(name, StringComparer.OrdinalIgnoreCase)) return false;
            string context = full + " " + metadata;
            return !ProtectedWords.Any(word => context.Contains(word, StringComparison.OrdinalIgnoreCase));
        }
        catch { return false; }
    }
    internal static bool SafetyAllowed(ProcessSafetyFacts f) => f.Identity && f.CurrentStandardUser && f.SameOwner && f.SameSession &&
        f.NotElevated && f.NotUiAccess && f.NotCritical && f.NotProtected && f.NotService && f.ApprovedImage && f.VisibleWindow;
    internal static bool EvidenceAllows(TrafficProcessIdentity identity, DateTime sampleStartUtc, DateTime socketSnapshotUtc, DateTime nowUtc)
    {
        try { return sampleStartUtc <= socketSnapshotUtc && socketSnapshotUtc <= nowUtc &&
            nowUtc-sampleStartUtc <= TimeSpan.FromSeconds(4) && nowUtc-socketSnapshotUtc <= TimeSpan.FromSeconds(2) &&
            identity.CreatedFileTime <= sampleStartUtc.ToFileTimeUtc(); }
        catch { return false; }
    }
    internal static ProcessActionResult Assess(TrafficProcessIdentity? expected) => Run(expected, false, LocalCloseMode.Graceful, false);
    internal static ProcessActionResult Execute(TrafficProcessIdentity? expected, LocalCloseMode mode, bool confirmed)
    {
        if (!confirmed) return Denied("هیچ اقدامی انجام نشد؛ تأیید لازم است.");
        if (mode != LocalCloseMode.Graceful && mode != LocalCloseMode.Force) return Denied("فرمان نامعتبر است.");
        return Run(expected, true, mode, confirmed);
    }
    private static ProcessActionResult Denied(string text) => new(false, text);
    private static ProcessActionResult Run(TrafficProcessIdentity? expected, bool execute, LocalCloseMode mode, bool confirmed)
    {
        if (expected == null || expected.Pid <= 4 || expected.Pid == Environment.ProcessId)
            return Denied("این ردیف شناسهٔ قابل کنترل ندارد یا متعلق به خود پایش شبکه است.");
        try
        {
            // The same exact handle is held from identity check through the operation.
            uint rights = Query | Synchronize | (execute && mode == LocalCloseMode.Force ? Terminate : 0u);
            using var handle = OpenProcess(rights, false, expected.Pid);
            if (handle.IsInvalid || Identity(handle, expected.Pid) is not {} current || !expected.Matches(current))
                return Denied("پردازش پایان یافته یا شناسه تغییر کرده است؛ ابتدا جدول را تازه‌سازی کنید.");
            if (!CheckPolicy(handle, current, out IntPtr window, out string reason))
                return Denied(reason);
            if (!execute) return new(true, "برنامهٔ محلی تأیید شد؛ ابتدا بستن عادی را امتحان کنید.");
            if (!confirmed || Identity(handle, expected.Pid) is not {} again || !expected.Matches(again) || !OwnsVisibleWindow(window, expected.Pid))
                return Denied("هویت یا پنجره تغییر کرد؛ هیچ اقدامی انجام نشد.");
            // WM_CLOSE is advisory and may show the application's own save prompt. Never escalate automatically.
            if (mode == LocalCloseMode.Graceful)
                return PostMessage(window, WmClose, IntPtr.Zero, IntPtr.Zero)
                    ? new(true, "درخواست بستن عادی ارسال شد؛ ممکن است برنامه تأیید ذخیره بخواهد.")
                    : Denied("ارسال درخواست بستن ممکن نبود؛ هیچ پایان اجباری انجام نشد.");
            // TerminateProcess applies ONLY to this previously validated handle; never a process tree or process name.
            return TerminateProcess(handle, 1)
                ? new(true, "درخواست پایان همان پردازش ارسال شد.")
                : Denied("ویندوز اجازهٔ پایان این پردازش را نداد.");
        }
        catch { return Denied("ایمنی و مالکیت این پردازش قابل تأیید نیست؛ هیچ اقدامی انجام نشد."); }
    }
    private static TrafficProcessIdentity? Identity(SafeProcessHandle h, int pid)
    {
        if (h.IsInvalid || GetProcessId(h) != (uint)pid || WaitForSingleObject(h,0) != WaitTimeout ||
            !GetProcessTimes(h,out long created,out _,out _,out _)) return null;
        var buffer = new StringBuilder(32768);
        int size = buffer.Capacity;
        if (created <= 0 || !QueryFullProcessImageName(h,0,buffer,ref size) || size <= 0) return null;
        string path = buffer.ToString();
        return Path.IsPathFullyQualified(path) ? new TrafficProcessIdentity(pid,created,path) : null;
    }
    private static bool CheckPolicy(SafeProcessHandle h, TrafficProcessIdentity id, out IntPtr window, out string reason)
    {
        window = IntPtr.Zero; reason = "پردازش سیستمی، سرویس، حفاظت‌شده یا غیرقابل تأیید است؛ کنترل غیرفعال است.";
        using var me = WindowsIdentity.GetCurrent();
        bool standard = me.User != null && !new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator);
        if (!standard) { reason = "کنترل فقط با اجرای عادی و غیرمدیریتی برنامه در دسترس است."; return false; }
        if (!OpenProcessToken(h,TokenQuery,out SafeAccessTokenHandle token)) return false;
        bool sameOwner, sameSession, notElevated, notUiAccess;
        using (token)
        using (var target = new WindowsIdentity(token.DangerousGetHandle()))
        {
            using var self = Process.GetCurrentProcess();
            sameOwner = target.User != null && target.User.Equals(me.User);
            sameSession = GetTokenInformation(token,12,out uint session,4,out _) && session != 0 && session == (uint)self.SessionId;
            notElevated = GetTokenInformation(token,20,out uint elevation,4,out _) && elevation == 0;
            notUiAccess = GetTokenInformation(token,26,out uint uiAccess,4,out _) && uiAccess == 0;
            if (!sameOwner || !sameSession || !notElevated || !notUiAccess)
            { reason = "مالک، نشست تعاملی یا سطح دسترسی پردازش مجاز نیست."; return false; }
        }
        bool notCritical = IsProcessCritical(h,out bool critical) && !critical;
        bool notProtected = GetProcessInformation(h,7,out uint protection,4) && protection == NoProtection;
        bool notService = TryConfirmNotService(id.Pid);
        if (!notCritical || !notProtected || !notService) return false;
        if (!File.Exists(id.ImagePath) || File.GetAttributes(id.ImagePath).HasFlag(FileAttributes.ReparsePoint)) return false;
        var info = FileVersionInfo.GetVersionInfo(id.ImagePath);
        string metadata = string.Join(" ", info.CompanyName, info.ProductName, info.FileDescription);
        bool approved = !string.IsNullOrWhiteSpace(info.ProductName ?? info.FileDescription) &&
            ApprovedImage(id.ImagePath,Environment.GetFolderPath(Environment.SpecialFolder.Windows),metadata);
        if (!approved) return false;
        using (var process = Process.GetProcessById(id.Pid)) window = process.MainWindowHandle;
        bool visible = OwnsVisibleWindow(window,id.Pid);
        if (!visible) reason = "پردازش پنجرهٔ اصلیِ قابل مشاهده ندارد؛ پردازش‌های پس‌زمینه کنترل نمی‌شوند.";
        return SafetyAllowed(new(true,standard,sameOwner,sameSession,notElevated,notUiAccess,notCritical,notProtected,notService,approved,visible));
    }
    private static bool OwnsVisibleWindow(IntPtr window,int pid) => window != IntPtr.Zero && IsWindow(window) &&
        IsWindowVisible(window) && GetAncestor(window,2) == window && GetWindowThreadProcessId(window,out uint owner) != 0 && owner == (uint)pid;
    // Microsoft Win32 EnumServicesStatusExW with SC_ENUM_PROCESS_INFO. An incomplete or inaccessible enumeration fails closed.
    private static bool TryConfirmNotService(int pid)
    {
        IntPtr manager = OpenSCManager(null,null,ScManagerEnumerate);
        if (manager == IntPtr.Zero) return false;
        IntPtr buffer = IntPtr.Zero;
        try
        {
            const int capacity = 256 * 1024;
            buffer = Marshal.AllocHGlobal(capacity);
            uint resume = 0;
            if (!EnumServicesStatusEx(manager,0,ServiceWin32,ServiceStateAll,buffer,capacity,out _,out uint count,ref resume,null) || resume != 0) return false;
            int stride = Marshal.SizeOf<ServiceEntry>();
            if (count > capacity/stride) return false;
            for (int i=0;i<count;i++)
                if (Marshal.PtrToStructure<ServiceEntry>(IntPtr.Add(buffer,i*stride)).Status.ProcessId == (uint)pid) return false;
            return true;
        }
        finally { if(buffer != IntPtr.Zero)Marshal.FreeHGlobal(buffer); CloseServiceHandle(manager); }
    }
    [StructLayout(LayoutKind.Sequential)] private struct ServiceStatus { public uint Type,State,Controls,Win32Exit,ServiceExit,CheckPoint,WaitHint,ProcessId,Flags; }
    [StructLayout(LayoutKind.Sequential)] private struct ServiceEntry { public IntPtr Name,DisplayName; public ServiceStatus Status; }
    [DllImport("kernel32.dll",SetLastError=true)] private static extern SafeProcessHandle OpenProcess(uint access,[MarshalAs(UnmanagedType.Bool)]bool inherit,int pid);
    [DllImport("kernel32.dll",SetLastError=true)] private static extern uint GetProcessId(SafeProcessHandle process);
    [DllImport("kernel32.dll",SetLastError=true)] private static extern uint WaitForSingleObject(SafeProcessHandle process,uint milliseconds);
    [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GetProcessTimes(SafeProcessHandle process,out long creation,out long exit,out long kernel,out long user);
    [DllImport("kernel32.dll",EntryPoint="QueryFullProcessImageNameW",CharSet=CharSet.Unicode,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool QueryFullProcessImageName(SafeProcessHandle process,uint flags,StringBuilder path,ref int size);
    [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool IsProcessCritical(SafeProcessHandle process,[MarshalAs(UnmanagedType.Bool)]out bool critical);
    [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GetProcessInformation(SafeProcessHandle process,int infoClass,out uint information,uint size);
    [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool TerminateProcess(SafeProcessHandle process,uint exitCode);
    [DllImport("advapi32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool OpenProcessToken(SafeProcessHandle process,uint access,out SafeAccessTokenHandle token);
    [DllImport("advapi32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GetTokenInformation(SafeAccessTokenHandle token,int kind,out uint value,uint size,out uint returned);
    [DllImport("advapi32.dll",EntryPoint="OpenSCManagerW",CharSet=CharSet.Unicode,SetLastError=true)] private static extern IntPtr OpenSCManager(string? machine,string? database,uint access);
    [DllImport("advapi32.dll",EntryPoint="EnumServicesStatusExW",CharSet=CharSet.Unicode,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool EnumServicesStatusEx(IntPtr manager,int level,uint types,uint state,IntPtr services,uint bufferSize,out uint bytesNeeded,out uint servicesReturned,ref uint resume,string? group);
    [DllImport("advapi32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool CloseServiceHandle(IntPtr handle);
    [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window,uint flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll",EntryPoint="PostMessageW",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool PostMessage(IntPtr window,uint message,IntPtr wParam,IntPtr lParam);
}
