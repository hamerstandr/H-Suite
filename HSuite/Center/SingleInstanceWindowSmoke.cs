using System;
using System.Windows;
namespace H.Center;

internal static class SingleInstanceWindowSmoke
{
    internal static void Run()
    {
        var window=new Window{Width=360,Height=260,ShowInTaskbar=false,Opacity=0,WindowStartupLocation=WindowStartupLocation.Manual,Left=-10000,Top=-10000};
        window.Show();window.UpdateLayout();
        try
        {
            window.WindowState=WindowState.Minimized;
            window.Hide();
            H.UI.WindowActivation.Show(window);window.UpdateLayout();
            if(!window.IsVisible || window.WindowState!=WindowState.Normal)throw new Exception("Hidden/minimized restore");
            window.WindowState=WindowState.Maximized;
            H.UI.WindowActivation.Show(window);window.UpdateLayout();
            if(window.WindowState!=WindowState.Maximized)throw new Exception("Activation changed maximized state");
            Console.WriteLine("PASS native WPF hidden/minimized restore and maximized state; foreground policy remains Windows-controlled");
        }
        finally{window.Close();}
    }
}
