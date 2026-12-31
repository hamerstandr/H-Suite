using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace H.Center;

internal static class RemoteWizardSmoke
{
    static void Check(bool condition,string label){if(!condition)throw new InvalidOperationException("Remote Wizard QA: "+label);}
    static T Complete<T>(Task<T> task)
    {
        if(!task.IsCompleted){
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
            timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
            timer.Start();
            var poll=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};
            poll.Tick+=(_,_)=>{if(task.IsCompleted){poll.Stop();frame.Continue=false;}};
            poll.Start();Dispatcher.PushFrame(frame);poll.Stop();timer.Stop();
        }
        Check(task.IsCompleted,"approval did not complete");
        return task.GetAwaiter().GetResult();
    }
    internal static void Run(Application app)
    {
        CenterChrome.Install(app);
        var output=Environment.GetEnvironmentVariable("HSUITE_REMOTE_UI_QA");
        void Snap(FrameworkElement visual,string name){
            if(string.IsNullOrEmpty(output))return;
            Directory.CreateDirectory(output);
            var bmp=new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth),(int)Math.Ceiling(visual.ActualHeight),96,96,PixelFormats.Pbgra32);
            var drawing=new DrawingVisual();using(var dc=drawing.RenderOpen()){var area=new Rect(0,0,visual.ActualWidth,visual.ActualHeight);dc.DrawRectangle(CenterChrome.Surface,null,area);if(visual.FlowDirection==FlowDirection.RightToLeft)dc.PushTransform(new ScaleTransform(-1,1,area.Width/2,0));dc.DrawRectangle(new VisualBrush(visual){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=area},null,area);if(visual.FlowDirection==FlowDirection.RightToLeft)dc.Pop();}bmp.Render(drawing);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using var file=File.Create(Path.Combine(output,name+".png"));png.Save(file);
        }
        foreach(var width in new[]{440d,680d}){
            var window=new LinkWindow("remote",null,true){Width=width,Height=720,FlowDirection=FlowDirection.RightToLeft,Opacity=0,ShowInTaskbar=false,Left=-10000,Top=-10000,WindowStartupLocation=WindowStartupLocation.Manual};
            window.Show();window.UpdateLayout();
            try{
                var tabs=window.WizardTabs;
                Check(tabs.Items.Count==5&&tabs.SelectedIndex==0&&window.OptionalPermissionsOff&&window.DefaultReadOnlyScopesOn,"distinct pages, two read-only scopes ON and sensitive permissions OFF");
                window.NetworkScopeSwitch.IsChecked=false;window.CompletedSnapshotSwitch.IsChecked=false;Check(!window.DefaultReadOnlyScopesOn&&window.ScopeSummaryText.Contains("شبکهٔ محلی خاموش")&&window.ScopeSummaryText.Contains("نام/حجم دانلود کامل خاموش"),"both scope switches can explicitly opt out");window.NetworkScopeSwitch.IsChecked=true;window.CompletedSnapshotSwitch.IsChecked=true;
                var pages=tabs.Items.Cast<TabItem>().ToArray();
                Check(pages.Select(t=>t.Content).Distinct().Count()==5,"pages have independent content");
                for(int i=0;i<pages.Length;i++){
                    tabs.SelectedIndex=i;window.UpdateLayout();
                    Check(pages[i].IsSelected&&pages[i].ActualWidth>=40&&pages[i].ActualHeight>=32,"page selection and hit area");
                    Check(pages[i].Content is ScrollViewer sc&&sc.ViewportHeight>90&&sc.ViewportWidth>200,"usable page scroll area");
                    Snap((FrameworkElement)window.Content,"remote-"+width+"-page-"+i);
                }
                var pane=window.WizardApproval;
                using var life=new CancellationTokenSource();
                var pending=pane.AskAsync("درخواست اتصال آزمایشی","فقط پس از تطبیق نشان آزمایشی تأیید کنید.",life.Token,canRemember:true,comparisonMark:"1234-ABCD-5678");
                window.UpdateLayout();
                Check(pane.Pending&&pane.Visibility==Visibility.Visible&&pane.RememberToggle.IsChecked==false,"visible inline prompt without default trust");
                Check(pane.ComparisonMark.Visibility==Visibility.Visible&&pane.ComparisonMark.FlowDirection==FlowDirection.LeftToRight&&pane.ComparisonMark.Text=="1234-ABCD-5678","comparison mark is exact and explicitly LTR");
                Check(!Complete(pane.AskAsync("درخواست دیگر","نباید جایگزین شود.",life.Token)).Approved,"concurrent request denied");
                Snap((FrameworkElement)window.Content,"remote-"+width+"-approval");
                var oldApprove=pane.AllowButton;pane.DenyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(!Complete(pending).Approved&&pane.Visibility==Visibility.Collapsed&&!pane.Pending,"deny clears prompt");
                var allow=pane.AskAsync("تأیید آزمایشی","عملیات یک‌باره",life.Token,canRemember:true);
                oldApprove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(!allow.IsCompleted,"old approval button cannot authorize new request");
                pane.AllowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var decision=Complete(allow);Check(decision.Approved&&!decision.Remember,"explicit allow without durable trust");
                var trust=pane.AskAsync("اعتماد آزمایشی","اختیاری",life.Token,canRemember:true);
                pane.RememberToggle.IsChecked=true;pane.AllowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(Complete(trust) is {Approved:true,Remember:true},"explicit checkbox only");
                using(var caller=new CancellationTokenSource()){
                    var cancel=pane.AskAsync("لغو آزمایشی","نشست قطع شد",life.Token,caller.Token);
                    var cancelledButton=pane.AllowButton;caller.Cancel();cancelledButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(!Complete(cancel).Approved&&!pane.Pending,"caller cancellation denies even a late click");
                }
                var timeout=pane.AskAsync("مهلت آزمایشی","پایان",life.Token,duration:TimeSpan.FromMilliseconds(30));
                Check(!Complete(timeout).Approved&&!pane.Pending,"expired request denies");
                var stopping=pane.AskAsync("پایان نشست","لغو",life.Token);pane.Cancel();
                Check(!Complete(stopping).Approved&&!pane.Pending,"stop cancels");
                var clipboard=pane.AskAsync("متن ساختگی","فقط این متن",life.Token,fullText:"نمونهٔ کاملاً مصنوعی؛ هیچ خواندن کلیپ‌بورد انجام نشد.");
                window.UpdateLayout();Snap((FrameworkElement)window.Content,"remote-"+width+"-clipboard");
                pane.DenyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(!Complete(clipboard).Approved,"clipboard has separate approval");
                Console.WriteLine("PASS H.Remote five real pages, "+width+"px, native inline explicit consent, concurrency, cancellation, timeout, scope defaults and synthetic clipboard");
            }finally{window.Close();}
        }
    }
}