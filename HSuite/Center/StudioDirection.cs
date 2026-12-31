using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace H.Center;

internal static class StudioDirection
{
    static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","studio-rtl.optin");
    static readonly bool Testing=Array.Exists(Environment.GetCommandLineArgs(),a=>a.StartsWith("--test-",StringComparison.Ordinal));
    internal static FlowDirection Current { get; private set; }=!Testing && File.Exists(FileName)
        ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    internal static void AddPicker(Panel panel)
    {
        var box=new CheckBox{Content="جهت پنجره از راست به چپ (RTL) · پیش‌فرض LTR",IsChecked=Current==FlowDirection.RightToLeft,
            Margin=new Thickness(6),MinHeight=36,Foreground=CenterChrome.Text};
        box.Click+=(_,_)=>{
            bool rtl=box.IsChecked==true;
            try{
                if(!Testing){
                    if(rtl){Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);File.WriteAllText(FileName,"RTL");}
                    else File.Delete(FileName);
                }
                Current=rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
                foreach(Window w in Application.Current.Windows)w.FlowDirection=Current;
            }catch(IOException){Failed();}
             catch(UnauthorizedAccessException){Failed();}
        };
        void Failed(){
            box.IsChecked=Current==FlowDirection.RightToLeft;
            MessageBox.Show("ذخیرهٔ جهت پنجره ممکن نشد.");
        }
        panel.Children.Add(box);
    }
}
