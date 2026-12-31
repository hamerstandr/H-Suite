using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace H.UI;

public static class WindowActivation
{
    /// <summary>Restore only the existing UI. If Windows denies focus, flash the taskbar without bypassing foreground restrictions.</summary>
    public static void ReportUnavailable()=>MessageBox.Show("هماهنگ‌سازی اجرای برنامه ممکن نشد. اگر برنامه باز است آن را از نوار وظایف نمایش دهید؛ اجرای دوم برای حفظ داده‌ها متوقف شد.","H Suite",MessageBoxButton.OK,MessageBoxImage.Information);
    public static void Show(Window? window)
    {
        if(window==null || window.Dispatcher.HasShutdownStarted || window.Dispatcher.HasShutdownFinished)return;
        if(!window.Dispatcher.CheckAccess()){window.Dispatcher.BeginInvoke(new Action(()=>Show(window)));return;}
        try
        {
            var ownerHandle=new WindowInteropHelper(window).Handle;
            if(!window.IsEnabled || (ownerHandle!=IntPtr.Zero&&!IsWindowEnabled(ownerHandle)))
            {
                var popup=ownerHandle==IntPtr.Zero?IntPtr.Zero:GetLastActivePopup(ownerHandle);
                var owned=window.OwnedWindows.Cast<Window>().Where(x=>x.IsVisible).ToArray();
                var target=owned.FirstOrDefault(x=>popup!=IntPtr.Zero&&new WindowInteropHelper(x).Handle==popup)
                    ??owned.LastOrDefault(x=>{var h=new WindowInteropHelper(x).Handle;return x.IsEnabled&&h!=IntPtr.Zero&&IsWindowEnabled(h);});
                if(target!=null){Show(target);return;}
            }
            if(!window.IsVisible)window.Show();
            if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;
            if(!window.Activate())
            {
                var handle=new WindowInteropHelper(window).Handle;
                if(handle!=IntPtr.Zero)
                {
                    var info=new FlashInfo{Size=(uint)Marshal.SizeOf<FlashInfo>(),Window=handle,Flags=2,Count=3};
                    FlashWindowEx(ref info);
                }
            }
        }
        catch(InvalidOperationException){/* Window is already closing. */}
    }
    [StructLayout(LayoutKind.Sequential)]
    struct FlashInfo { public uint Size;public IntPtr Window;public uint Flags;public uint Count;public uint Timeout; }
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool FlashWindowEx(ref FlashInfo info);
}
