using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using DownloadManagerH.Models;

internal static class Program
{
    static readonly HashSet<string> Events = new() {"Click","SelectionChanged","TextChanged","MouseDoubleClick","KeyDown","LoadingRow","ContextMenuOpening","Loaded","Checked","Unchecked","PreviewKeyDown","MouseDown","MouseUp","ValueChanged","Closing","Closed","Drop","DragOver"};
    [STAThread] static int Main(string[] args)
    {
        if(args.Length!=2) { Console.Error.WriteLine("usage: visual QA <source-dir> <output-dir>"); return 2; }
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        Directory.CreateDirectory(args[1]);
        app.Resources["GroupColorConverter"]=new GroupColorConverter(); app.Resources["StatusColorConverter"]=new StatusColorConverter(); app.Resources["CompletedOnlyConverter"]=new CompletedOnlyConverter();
        foreach(var theme in new[]{"ModernThemeEnhanced","DarkTheme"})
        {
            app.Resources.MergedDictionaries.Clear();
            foreach(var name in new[]{"ModernTheme","ColorfulIcons","DownloadGlass",theme})
                app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/DownloadManagerH;component/res/"+name+".xaml")});
            foreach(var (view,width,height) in new[]{("Windows/MainWindow.xaml",760,480),("Windows/SettingsWindow.xaml",530,460),("Windows/Dialog/InputDialog.xaml",490,460),("Windows/Dialog/BulkAddDialog.xaml",580,480),("Windows/Dialog/CompletDialog.xaml",550,400)})
            {
                var basename=Path.GetFileNameWithoutExtension(view);
                try {
                    var window=Load(Path.Combine(args[0],view));
                    var root=(FrameworkElement)window.Content;
                    window.Width=width; window.Height=height;
                    root.Measure(new Size(width-16,height-42)); root.Arrange(new Rect(0,0,width-16,height-42)); root.UpdateLayout();
                    Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Render);
                    root.UpdateLayout();
                    var output=Path.Combine(args[1],theme+"-"+basename+".png");
                    Render(root,output,width-16,height-42);
                    var buttons=Descendants<Button>(root).Where(b=>b.Visibility==Visibility.Visible).ToArray();
                    var valid=0;
                    foreach(var b in buttons)
                    {
                        if(b.Background is not SolidColorBrush bg || b.Foreground is not SolidColorBrush fg) continue;
                        var labels=Descendants<TextBlock>(b).Where(t=>t.Visibility==Visibility.Visible&&!string.IsNullOrWhiteSpace(t.Text)).ToArray();
                        foreach(var t in labels){
                            if(t.Foreground is not SolidColorBrush label || Ratio(bg.Color,label.Color)<4.5) throw new Exception("low contrast: "+t.Text);
                            if(t.ActualWidth>0&&t.DesiredSize.Width>t.ActualWidth+t.Margin.Left+t.Margin.Right+1.5) throw new Exception("clipped label: "+t.Text);
                            valid++;
                        }
                        if(b.IsEnabled && Ratio(bg.Color,fg.Color)<4.5) throw new Exception("low button foreground");
                        // Disabled state is tested on this detached, inert layout only.
                        if(b.IsEnabled){b.IsEnabled=false;root.UpdateLayout();var shell=b.Template?.FindName("shell",b) as Border;
                        if(shell?.Background is SolidColorBrush disabled&&b.Foreground is SolidColorBrush disabledFg&&Ratio(disabled.Color,disabledFg.Color)<4.5)throw new Exception("low disabled contrast");
                        b.IsEnabled=true; }
                    }
                    if(basename=="SettingsWindow"){
                        var scroll=Descendants<ScrollViewer>(root).FirstOrDefault();
                        var chrome=buttons.FirstOrDefault(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="افزونه کروم"); if(scroll!=null&&chrome!=null){var pos=chrome.TranslatePoint(new Point(0,0),scroll);scroll.ScrollToVerticalOffset(Math.Max(0,scroll.VerticalOffset+pos.Y-30));} root.UpdateLayout();Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Render);root.UpdateLayout();
                        Render(root,Path.Combine(args[1],theme+"-"+basename+"-browser.png"),width-16,height-42);
                    }
                    Console.WriteLine($"PASS {theme} {basename} {width}x{height}: {buttons.Length} buttons, {valid} text labels");
                } catch(Exception e){Console.Error.WriteLine($"FAIL {theme} {basename}: {e}");return 1;}
            }
        }
        app.Shutdown();return 0;
    }
    static Window Load(string path){
        XNamespace x="http://schemas.microsoft.com/winfx/2006/xaml";
        var markup=System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(path), @"clr-namespace:[^"";]+(?="")", m=>m.Value+";assembly=DownloadManagerH"); var doc=XDocument.Parse(markup,LoadOptions.PreserveWhitespace);
        doc.Root!.Attribute(x+"Class")?.Remove();
        doc.Descendants().Where(e=>e.Name.LocalName=="EventSetter").Remove();
        foreach(var a in doc.Root.DescendantsAndSelf().Attributes().ToArray()){
            if(a.IsNamespaceDeclaration && a.Value.StartsWith("clr-namespace:")&&!a.Value.Contains(";assembly="))a.Value+=";assembly=DownloadManagerH";
            else if(Events.Contains(a.Name.LocalName)||a.Name.LocalName=="Icon"&&a.Parent==doc.Root)a.Remove();
        }
        return (Window)XamlReader.Parse(doc.ToString(SaveOptions.DisableFormatting));
    }
    static IEnumerable<T> Descendants<T>(DependencyObject root) where T:DependencyObject{
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
            var child=VisualTreeHelper.GetChild(root,i); if(child is T t)yield return t;
            foreach(var r in Descendants<T>(child))yield return r;
        }
    }
    static void Render(FrameworkElement root,string output,int w,int h){
        var dw=new DrawingVisual();
        using(var dc=dw.RenderOpen()){
            dc.DrawRectangle((Brush)Application.Current.FindResource("DmGlassCanvas"),null,new Rect(0,0,w,h));

        }
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32); bitmap.Render(dw); bitmap.Render(root);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var f=File.Create(output);encoder.Save(f);
    }
    static double Ratio(Color a,Color b){
        double Lum(Color c){double L(byte x){double t=x/255d;return t<=.04045?t/12.92:Math.Pow((t+.055)/1.055,2.4);}return .2126*L(c.R)+.7152*L(c.G)+.0722*L(c.B);}
        double x=Lum(a),y=Lum(b); return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
}