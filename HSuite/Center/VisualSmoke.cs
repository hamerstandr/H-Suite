using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace H.Center;

internal static class VisualSmoke
{
    static IEnumerable<T> Descendants<T>(DependencyObject root) where T:DependencyObject
    {
        if(root is T item)yield return item;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var child in Descendants<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
    }
    internal static void Run(Window home,string output)
    {
        Directory.CreateDirectory(output);
        var lines=new List<string>();
        void Test(Window w,string name,double width,double height)
        {
            w.ShowInTaskbar=false;w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Left=-10000;w.Top=-10000;w.Opacity=0;w.Width=width;w.Height=height;
            w.Show();w.UpdateLayout();
            w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));w.UpdateLayout();
            if(!SystemParameters.HighContrast && Descendants<CheckBox>(w).Any(c=>c.IsVisible && c.Template.FindName("Track",c)==null))
                throw new InvalidOperationException(name+" missing switch");
            if(w.Icon==null || w.ActualWidth<width-10 || w.ActualHeight<height-10)
                throw new InvalidOperationException(name+" window/icon");
            var buttons=Descendants<Button>(w).Where(b=>b.Content is Grid).ToArray();
            if(buttons.Length<2 || buttons.Any(b=>string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(b))))
                throw new InvalidOperationException(name+" icon captions");
            if(name.StartsWith("home") && buttons.Length<20)
                throw new InvalidOperationException(name+" home actions: "+buttons.Length);
            if(name=="remote")
            {
                var sharing=Descendants<CheckBox>(w).Single(box=>Equals(box.Content,"اجازهٔ ارسال و دریافت فایل در نشست اندروید"));
                var send=buttons.Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="انتخاب فایل برای ارسال به گوشی");
                if(!SystemParameters.HighContrast &&
                   !Descendants<TextBlock>(sharing).Any(t=>t.TextWrapping==TextWrapping.Wrap))
                    throw new InvalidOperationException("Remote checkbox text does not wrap");
                if(sharing.IsChecked==true || send.IsEnabled)
                    throw new InvalidOperationException("Remote sharing must start disabled");
                sharing.IsChecked=true;
                if(!send.IsEnabled)
                    throw new InvalidOperationException("Remote file chooser should be enabled after consent");
                sharing.IsChecked=false;
                if(send.IsEnabled)
                    throw new InvalidOperationException("Remote file chooser stayed enabled after consent was revoked");
                var settings=Descendants<Expander>(w).Single(e=>Equals(e.Header,"تنظیمات دریافت"));
                settings.IsExpanded=true;
                w.UpdateLayout();
                if(!Descendants<CheckBox>(settings).Any(box=>Equals(box.Content,"برای نام فایل و محل ذخیره از من بپرس")) ||
                   !Descendants<Button>(settings).Any(b=>Equals(b.Content,"انتخاب پوشهٔ پیش‌فرض")) ||
                   !Descendants<ProgressBar>(w).Any())
                    throw new InvalidOperationException("Remote receive settings or transfer progress missing");
                settings.IsExpanded=false;
                w.UpdateLayout();
                lines.Add("PASS remote file consent, receive settings, and progress");
            }
            var view=(FrameworkElement)w.Content;
            var bitmap=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(view);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(view.FlowDirection==FlowDirection.RightToLeft ? new TransformedBitmap(bitmap,new ScaleTransform(-1,1)) : (BitmapSource)bitmap));
            using(var f=File.Create(Path.Combine(output,name+".png")))png.Save(f);
            if(name.StartsWith("storage") || name.StartsWith("home-")){
                foreach(var scale in new[]{1.25,1.5}){
                    var hi=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth*scale),(int)Math.Ceiling(view.ActualHeight*scale),96*scale,96*scale,PixelFormats.Pbgra32);
                    hi.Render(view);
                    var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(view.FlowDirection==FlowDirection.RightToLeft?new TransformedBitmap(hi,new ScaleTransform(-1,1)):(BitmapSource)hi));
                    using var f=File.Create(Path.Combine(output,$"{name}-{scale*100}.png"));enc.Save(f);
                }
            }
            lines.Add($"PASS {name} {w.ActualWidth}x{w.ActualHeight}: {buttons.Length} labeled icon actions");
            w.Hide();
        }
        try{
            SupportPanel.Verify();
            lines.Add("PASS support panel passive default, formatted card and explicit accessible copy");
            Test(home,"home-narrow",420,540);
            Test(home,"home-wide",780,730);
            home.FlowDirection=FlowDirection.RightToLeft;
            Test(home,"home-rtl",420,540);
            home.Show(); home.UpdateLayout();
            var support = Descendants<Expander>(home).Single(e=>System.Windows.Automation.AutomationProperties.GetName(e)==SupportPanel.Title);
            if(support.IsExpanded || support.Header is not TextBlock heading || !Equals(heading.Foreground.ToString(),CenterChrome.Text.ToString())) throw new InvalidOperationException("Support panel default/heading contrast.");
            support.IsExpanded=true;
            home.UpdateLayout();
            ((ScrollViewer)home.Content).ScrollToBottom();
            home.UpdateLayout();
            var card=Descendants<TextBox>(support).Single();
            var ft=new FormattedText(card.Text,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface(card.FontFamily,card.FontStyle,card.FontWeight,card.FontStretch),card.FontSize,card.Foreground,VisualTreeHelper.GetDpi(card).PixelsPerDip);
            var available=card.ActualWidth-card.Padding.Left-card.Padding.Right-card.BorderThickness.Left-card.BorderThickness.Right;
            if(available<ft.WidthIncludingTrailingWhitespace || card.ActualHeight<44 || card.Text!=SupportPanel.DisplayNumber)
                throw new InvalidOperationException("Support card not readable in compact RTL layout.");
            Test(home,"home-support-rtl",420,540);
            home.Close();
            var wizard=new ConnectionWizard(output,_=>throw new InvalidOperationException("Unexpected launch"));
            Test(wizard,"wizard",430,510);wizard.Close();
            var link=Program.BuildWindow(Application.Current,"remote",false);
            Test(link,"remote",430,540);link.Close();
            var storage=new Storage();
            Test(storage,"storage",450,470);
            storage.Exercise(output);Test(storage,"storage-wide",980,700);
            storage.FlowDirection=FlowDirection.RightToLeft;
            Test(storage,"storage-rtl",460,670);storage.Close();
            File.WriteAllLines(Path.Combine(output,"layout-report.txt"),lines);
        }catch(Exception e){File.WriteAllText(Path.Combine(output,"layout-error.txt"),e.ToString());throw;}
    }
}
