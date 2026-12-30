using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace H.Center;

internal static class StudioTray
{
    const string Key=@"HKEY_CURRENT_USER\Software\HSuite";
    const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name="HSuiteStudio";
    static bool Keep => Registry.GetValue(Key,"KeepStudio",0) is 1;

    internal static void Settings(Panel panel)
    {
        void Option(string label,bool value,Action<bool> save){
            var control=new CheckBox{Content=label,IsChecked=value,Foreground=CenterChrome.Text,Margin=new Thickness(5,8,5,8)};
            bool reverting=false;
            void Changed(object sender,RoutedEventArgs args){
                if(reverting)return;
                try{save(control.IsChecked==true);}
                catch(Exception e){
                    reverting=true;
                    try{control.IsChecked=!control.IsChecked;}finally{reverting=false;}
                    MessageBox.Show(e.Message);
                }
            }
            control.Checked+=Changed;
            control.Unchecked+=Changed;
            panel.Children.Add(control);
        }
        Option("با بستن پنجره، استودیو در پس‌زمینه بماند",Keep,
            on=>Registry.SetValue(Key,"KeepStudio",on?1:0));
        using var run=Registry.CurrentUser.OpenSubKey(Run);
        Option("اجرای استودیو در پس‌زمینه هنگام ورود به ویندوز",run?.GetValue(Name)!=null,on=>{
            using var writable=Registry.CurrentUser.CreateSubKey(Run);
            if(on){
                var exe=Environment.ProcessPath!;
                var args=System.IO.Path.GetFileNameWithoutExtension(exe).Equals("dotnet",StringComparison.OrdinalIgnoreCase)
                    ? $" \"{typeof(StudioTray).Assembly.Location}\"":"";
                writable.SetValue(Name,$"\"{exe}\"{args} --background");
            }else writable.DeleteValue(Name,false);
        });
    }

    internal static Forms.NotifyIcon Attach(Window window)
    {
        var menu=new Forms.ContextMenuStrip{RightToLeft=Forms.RightToLeft.Yes};
        var icon=new Forms.NotifyIcon{Text="H Suite • استودیو",ContextMenuStrip=menu,
            Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!)??System.Drawing.SystemIcons.Application,Visible=true};
        bool exit=false;
        void Restore(){window.Show();window.WindowState=WindowState.Normal;window.Activate();}
        icon.DoubleClick+=(_,_)=>Restore();
        menu.Items.Add("نمایش استودیو",null,(_,_)=>Restore());
        menu.Items.Add("خروج از استودیو",null,(_,_)=>{exit=true;window.Close();});
        window.Closing+=(_,e)=>{if(!exit && Keep){e.Cancel=true;window.Hide();}};
        window.Closed+=(_,_)=>{icon.Visible=false;menu.Dispose();};
        return icon;
    }
}
