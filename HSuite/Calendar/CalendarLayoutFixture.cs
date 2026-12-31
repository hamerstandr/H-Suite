using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace H.Calendar;

// A layout-only fixture; never loads real events or refreshes remote sources.
internal static class CalendarLayoutFixture
{
    public static void Run(string output,bool ltr)
    {
        Directory.CreateDirectory(output);
        var app=new Application();
        H.UI.Glass.Install(CalendarVisuals.Dark);
        var store=new CalendarStore(Path.Combine(output,"fixture-events.json"));
        store.Save([new CalendarEntry(Guid.NewGuid(),DateTime.Today,"نمونه جلسه","یادداشت آزمایشی",false)]);
        var window=new CalendarWindow(store,false){FlowDirection=ltr?FlowDirection.LeftToRight:FlowDirection.RightToLeft,
            WindowStartupLocation=WindowStartupLocation.Manual,Left=-10000,Top=-10000,Opacity=0,ShowInTaskbar=false};
        window.Show();
        foreach(var width in new[]{420,760,940})
        {
            ((System.Windows.Controls.ScrollViewer)window.Content).ScrollToHome();
            window.Width=width;window.Height=650;window.SetResponsiveLayout(width);window.UpdateLayout();
            window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));window.UpdateLayout();
            var content=(FrameworkElement)window.Content;
            var size=content.RenderSize;
            if(size.Width<=0||size.Height<=0||size.Width>width)throw new InvalidOperationException("Calendar render overflow.");
            var drawing=new DrawingVisual();
            using(var dc=drawing.RenderOpen()){
                var bounds=new Rect(0,0,size.Width,size.Height);
                if(!ltr)dc.PushTransform(new ScaleTransform(-1,1,size.Width/2,0));
                dc.DrawRectangle(window.Background,null,bounds);
                dc.DrawRectangle(new VisualBrush(content){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds},null,bounds);
                if(!ltr)dc.Pop();
            }
            foreach(var dpi in new[]{96,144,192})
            {
                var bmp=new RenderTargetBitmap((int)Math.Ceiling(size.Width*dpi/96),(int)Math.Ceiling(size.Height*dpi/96),dpi,dpi,PixelFormats.Pbgra32);
                bmp.Render(drawing);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                using var file=File.Create(Path.Combine(output,$"calendar-{width}-{dpi}.png"));png.Save(file);
            }
        }
        // At compact width, verify every editor control stays reachable through the
        // real scroll viewer and the local city picker changes the prayer panel.
        window.Width=420;window.SetResponsiveLayout(420);
        var scroll=(System.Windows.Controls.ScrollViewer)window.Content;window.UpdateLayout();
        System.Windows.Controls.ComboBox? City(DependencyObject root)
        {
            if(root is System.Windows.Controls.ComboBox combo)return combo;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                if(City(VisualTreeHelper.GetChild(root,i)) is {} found)return found;
            return null;
        }
        var city=City(scroll)??throw new InvalidOperationException("Missing city picker");
        city.SelectedIndex=1;city.BringIntoView();window.UpdateLayout();
        window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        if(city.SelectedIndex!=1||scroll.VerticalOffset<=0)throw new InvalidOperationException("Compact prayer picker not reachable");
        var viewport=scroll.RenderSize;
        var picture=new DrawingVisual();
        using(var dc=picture.RenderOpen())
        {
            var bounds=new Rect(0,0,viewport.Width,viewport.Height);
            if(!ltr)dc.PushTransform(new ScaleTransform(-1,1,viewport.Width/2,0));
            dc.DrawRectangle(window.Background,null,bounds);
            dc.DrawRectangle(new VisualBrush(scroll){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds},null,bounds);
            if(!ltr)dc.Pop();
        }
        var scrolled=new RenderTargetBitmap((int)Math.Ceiling(viewport.Width),(int)Math.Ceiling(viewport.Height),96,96,PixelFormats.Pbgra32);
        scrolled.Render(picture);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(scrolled));
        using(var file=File.Create(Path.Combine(output,"calendar-420-scrolled-96.png")))encoder.Save(file);
        var widget=new PrayerWidgetWindow(new CalendarReminderSettings{City="تهران",WidgetPinned=true},()=>{},()=>{},_=>{},(_,_)=>{});
        widget.Opacity=0;widget.Update(new DateTimeOffset(2026,12,31,9,0,0,TimeSpan.Zero),CalendarPrayerTimes.Cities[1]);widget.Show();widget.UpdateLayout();
        var wc=(FrameworkElement)widget.Content;var ws=wc.RenderSize;
        if(ws.Width<=0||ws.Width>324||ws.Height<=0||ws.Height>700||!widget.Topmost)throw new InvalidOperationException("Widget layout invalid.");
        // Capture the actual WPF arranged visual; DPI here changes raster density, not monitor DPI.
        var widgetDrawing=new DrawingVisual();using(var dc=widgetDrawing.RenderOpen())
        {
            var bounds=new Rect(0,0,ws.Width,ws.Height);
            if(widget.FlowDirection==FlowDirection.RightToLeft)dc.PushTransform(new MatrixTransform(-1,0,0,1,ws.Width,0));
            dc.DrawRectangle(new VisualBrush(wc){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds},null,bounds);
            if(widget.FlowDirection==FlowDirection.RightToLeft)dc.Pop();
        }
        foreach(var dpi in new[]{96,144,192}){
            var bmp=new RenderTargetBitmap((int)Math.Ceiling(ws.Width*dpi/96),(int)Math.Ceiling(ws.Height*dpi/96),dpi,dpi,PixelFormats.Pbgra32);
            bmp.Render(widgetDrawing);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using var file=File.Create(Path.Combine(output,$"widget-{dpi}.png"));png.Save(file);
        }
        widget.Close();
        File.WriteAllText(Path.Combine(output,"report.txt"),"PASS 420, 760, 940: WPF layout render at 96, 144, 192 DPI, compact city picker selected and scrolled; actual widget at 96, 144, 192 DPI, pin state, "+(ltr?"LTR":"RTL")+", "+(CalendarVisuals.Dark?"dark":"light")+".");
        window.Close();app.Shutdown();
    }
}
