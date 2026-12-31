using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TrafficWatch.Control;
using TrafficWatch.Models.Dashboard;
using TrafficWatch.Services;
using TrafficWatch.Services.Detail;
using TrafficWatch.View;
using TrafficWatch.View.Dashboard;
using TrafficWatch.View.Detail;
using TrafficWatch.View.Monitor;

namespace TrafficWatch
{
    // Run from the real app entry point, before history, capture, tray registration,
    // local server, adapter enumeration, process inspection or user configuration.
    internal static class VisualFixture
    {
        static T? Find<T>(DependencyObject root) where T:DependencyObject
        {
            if(root is T item)return item;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)if(Find<T>(VisualTreeHelper.GetChild(root,i)) is T child)return child;
            return null;
        }
        static int CountVisual<T>(DependencyObject root) where T:DependencyObject { int count=root is T?1:0;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)count+=CountVisual<T>(VisualTreeHelper.GetChild(root,i));return count; }
        static void Value(FrameworkElement root,string name,string value)
        {
            if(root.FindName(name) is TextBlock text)text.Text=value;
            else if(root.FindName(name) is Label label)label.Content=value;
        }
        static void Chart(FrameworkElement root)
        {
            if(root.FindName("Chart1") is not ChartTraffic chart)return;
            chart.History=true;
            for(int i=0;i<42;i++){chart.Downloaded(100+Math.Sin(i*.4)*50+i*12);chart.Uploaded(40+Math.Cos(i*.55)*20+i*4);}
        }
        static void Capture(FrameworkElement item,int width,int height,FlowDirection direction,string file)
        {
            FrameworkElement content=item;
            Brush background=(Brush)Application.Current.FindResource("WindowBackground");
            item.FlowDirection=direction;
            if(item is Window window){window.Width=width;window.Height=height;content=(FrameworkElement)window.Content;background=window.Background??background;}
            content.Width=Math.Max(1,width-content.Margin.Left-content.Margin.Right);content.Height=Math.Max(1,height-content.Margin.Top-content.Margin.Bottom);content.FlowDirection=direction;content.InvalidateMeasure();content.InvalidateArrange();
            content.Measure(new Size(width,height));content.Arrange(new Rect(0,0,width,height));content.UpdateLayout();
            if(content.ActualWidth<=0||content.ActualHeight<=0||content.ActualWidth>width+1)throw new InvalidOperationException("Invalid viewport "+Path.GetFileName(file)+" actual "+content.ActualWidth+"x"+content.ActualHeight+" expected "+width+"x"+height);
            var drawing=new DrawingVisual();
            using(var dc=drawing.RenderOpen())
            {
                var bounds=new Rect(0,0,width,height);

                dc.DrawRectangle(background,null,bounds);
                var placement=new Rect(content.Margin.Left,content.Margin.Top,content.ActualWidth,content.ActualHeight);
                dc.DrawRectangle(new VisualBrush(content){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,content.ActualWidth,content.ActualHeight)},null,placement);

            }
            var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);bitmap.Render(drawing);
            if(item is PopWindow){var pixels=new byte[width*height*4];bitmap.CopyPixels(pixels,width*4,0);int Alpha(int x,int y)=>pixels[(y*width+x)*4+3]; if(Alpha(0,0)!=0||Alpha(width-1,0)!=0||Alpha(0,height/2)!=0||Alpha(width-1,height/2)!=0||Alpha(width/2,height/2)<230)throw new InvalidOperationException("Floating perimeter is not transparent or surface not readable: "+Path.GetFileName(file));}
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create(file))png.Save(stream);
            if(item is PopWindow&&Path.GetFileName(file)=="floating.png"){int dw=width*3/2,dh=height*3/2;var scaled=new RenderTargetBitmap(dw,dh,144,144,PixelFormats.Pbgra32);scaled.Render(drawing);var px=new byte[dw*dh*4];scaled.CopyPixels(px,dw*4,0);if(px[3]!=0||px[(dw-1)*4+3]!=0||px[(dw*(dh/2))*4+3]!=0||px[((dh/2)*dw+dw/2)*4+3]<230)throw new InvalidOperationException("150% DPI alpha");var high=new PngBitmapEncoder();high.Frames.Add(BitmapFrame.Create(scaled));using var hs=File.Create(Path.Combine(Path.GetDirectoryName(file)!,"floating-dpi150.png"));high.Save(hs);}
        }
        static double Lum(Color c){double F(double s){s/=255;return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);}return .2126*F(c.R)+.7152*F(c.G)+.0722*F(c.B);}
        static double Contrast(string foreground,string background)
        {
            var a=Lum(((SolidColorBrush)Application.Current.FindResource(foreground)).Color);
            var b=Lum(((SolidColorBrush)Application.Current.FindResource(background)).Color);
            return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
        }
        internal static async void Run(App app,string[] args)
        {
            var index=Array.IndexOf(args,"--test-visual");string? output=index>=0&&index+1<args.Length?args[index+1]:null;
            if(string.IsNullOrWhiteSpace(output)){app.Shutdown(1);return;}
            Directory.CreateDirectory(output);
            try
            {
                using var report=new StreamWriter(Path.Combine(output,"report.txt"));
                foreach(var (fg,bg) in new[]{("TrafficInk","TrafficSurface"),("TrafficMuted","TrafficSurface"),("TrafficAccent","TrafficSurface"),("TrafficSend","TrafficSurface"),("TrafficInk","TrafficControl"),("TrafficInk","TrafficSelected")})
                {
                    var ratio=Contrast(fg,bg);report.WriteLine($"{fg}/{bg} {ratio:F2}");if(ratio<4.5)throw new InvalidOperationException("Low contrast "+fg);
                }
                using(var c=new CancellationTokenSource())if(await StartupDeadline.RunAsync(()=>{},TimeSpan.FromSeconds(1),c)!=StartupDeadline.Result.Ready)throw new InvalidOperationException("Startup ready");
                using(var c=new CancellationTokenSource())if(await StartupDeadline.RunAsync(()=>throw new InvalidOperationException(),TimeSpan.FromSeconds(1),c)!=StartupDeadline.Result.Failed)throw new InvalidOperationException("Startup failed");
                using(var c=new CancellationTokenSource())if(await StartupDeadline.RunAsync(()=>Thread.Sleep(90),TimeSpan.FromMilliseconds(20),c)!=StartupDeadline.Result.TimedOut)throw new InvalidOperationException("Startup timeout");
                report.WriteLine("PASS startup ready/failed/timed-out policy (synthetic)");
                var direction=args.Contains("--ltr")?FlowDirection.LeftToRight:FlowDirection.RightToLeft;
                void Snap(FrameworkElement x,string name,int w,int h){Capture(x,w,h,direction,Path.Combine(output,name+".png"));report.WriteLine($"PASS {name} {w}x{h}");report.Flush();}
                var pop=new PopWindow(true);
                Value(pop,"lblDownload","2.4 MB/s");Value(pop,"lblUpload","240 KB/s");Value(pop,"lblBytesReceived","1.32 GB");Value(pop,"lblBytesSent","82 MB");Value(pop,"lblInterfaceType","Ethernet");Value(pop,"labelIPAddress","192.0.2.10");Value(pop,"CaptureStatusText","نمونه آزمایشی");
                if(pop.FindName("cmbInterface") is ComboBox adapter){adapter.Items.Add("شبکه آزمایشی");adapter.SelectedIndex=0;}
                Snap(pop,"floating",292,352);
                foreach(var level in new[]{ConnectivityLevel.Disconnected,ConnectivityLevel.LocalNetwork,ConnectivityLevel.Intranet,ConnectivityLevel.Internet})
                {
                    pop.RenderConnection(level);
                    Snap(pop,"connection-"+level,292,352);
                    var compact=new PopWindow(true,false);
                    compact.RenderConnection(level);
                    Snap(compact,"compact-connection-"+level,292,94);
                    if(Contrast(ConnectivityMonitor.ColorKey(level),"TrafficControl")<4.5)throw new InvalidOperationException("Connection status contrast");
                }
                if(pop.FindName("M3") is Grid graph&&pop.FindName("R0") is RowDefinition row){graph.Visibility=Visibility.Visible;row.Height=GridLength.Auto;}
                Chart(pop);Snap(pop,"floating-chart",292,475);
                var dashboard=new DashboardView(true);Snap(dashboard,"dashboard",440,360);Snap(dashboard,"dashboard-wide",760,520);
                var addon=new AddonInfo{Name="ابزار آزمایشی",Description="نمایش وضعیت نمونه"};
                Snap(new DownloadManagerTab(addon,true),"download-addon",440,360);
                Snap(new MusicPlayerTab(addon),"music-addon",440,360);
                Snap(new SystemMonitorTab(addon,true),"system-addon",440,360);
                Snap(new GenericAddonTab(addon),"generic-addon",440,360);
                var settings=new WindowSetting(true);
                DateTime observed=DateTime.UtcNow;
                var trafficRows=new[]{
                    new TrafficUsageRow(new TrafficProcessIdentity(1234,123456,@"C:\QA\OrdinaryDemo.exe"),1234,"نمونهٔ مرورگر",8000000,42000000,24500,2400000,observed),
                    new TrafficUsageRow(null,4321,"پردازش تأییدنشده",2000000,12000000,0,0,observed),
                    new TrafficUsageRow(null,null,"نامشخص / بدون شناسه",150,900,0,0,observed)};
                var thousands=Enumerable.Range(1,1024).Select(i=>new TrafficUsageRow(null,i+10000,"نمونه آزمایشی "+i,100,200,0,0,observed)).ToArray();
                settings.SetUsageFixture(thousands);
                Snap(settings,"settings-1024-virtualized",440,550);
                var virtualGrid=(DataGrid)settings.FindName("UsageTable"); int realized=CountVisual<DataGridRow>(virtualGrid); if(virtualGrid.Items.Count!=1024||realized<1||realized>80)throw new InvalidOperationException("Virtualization realized "+realized+" of 1024");report.WriteLine("PASS virtualized 1024 rows, realized "+realized);
                settings.SetUsageFixture(trafficRows);
                var tabs=(TabControl)settings.FindName("SettingsTabs");
                if(tabs.SelectedIndex!=0||((TabItem)tabs.Items[0]).Header.ToString()!="ترافیک زنده"||((TabItem)tabs.Items[tabs.Items.Count-1]).Header.ToString()!="H Suite")
                    throw new InvalidOperationException("Wrong default or H Suite placement");
                var table=(DataGrid)settings.FindName("UsageTable");
                var search=(TextBox)settings.FindName("UsageSearch");
                var normal=(Button)settings.FindName("CloseProcessButton"); var force=(Button)settings.FindName("ForceProcessButton");
                if(table.Items.Count!=3||normal.IsEnabled||force.IsEnabled||string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(force)))
                    throw new InvalidOperationException("Fixture data or safe controls");
                Snap(settings,"settings",440,550);
                if(!VirtualizingPanel.GetIsVirtualizing(table)||VirtualizingPanel.GetVirtualizationMode(table)!=VirtualizationMode.Recycling||!ScrollViewer.GetCanContentScroll(table))throw new InvalidOperationException("Virtualized traffic list");
                if(table.Columns[0].ActualWidth<118||table.Columns[1].ActualWidth<66||table.Columns.Skip(2).Any(col=>col.ActualWidth<98))
                    throw new InvalidOperationException("Usage columns are too narrow");
                search.Text="۱۲۳۴";
                if(table.Items.Count!=1||((TrafficUsageRow)table.Items[0]).ProcessId!=1234)
                    throw new InvalidOperationException("Persian PID filter");
                search.Text="یافت نشد";
                if(table.Items.Count!=0||((TextBlock)settings.FindName("UsageEmpty")).Visibility!=Visibility.Visible)
                    throw new InvalidOperationException("Empty search state");
                Snap(settings,"settings-empty",440,550);
                search.Text="";
                if(table.Items.Count!=3)throw new InvalidOperationException("Search reset");
                table.SelectedIndex=0;
                if(settings.FindName("UsageSelectionPanel") is not Border selectionPanel||selectionPanel.Visibility!=Visibility.Visible||settings.FindName("UsageSelectedName") is not TextBlock selectedName||!selectedName.Text.Contains("1234"))throw new InvalidOperationException("Selected process menu");
                // Only render the synthetic confirmed-control appearance. This layout-only window cannot execute any action.
                normal.IsEnabled=true;force.IsEnabled=true;Value(settings,"UsageSelectionState","برنامهٔ نمونه تأیید شد؛ ابتدا بستن عادی را امتحان کنید.");
                Snap(settings,"settings-selected-compact",440,550);
                Snap(settings,"settings-wide",760,620);
                if(table.ItemContainerGenerator.ContainerFromIndex(0) is not DataGridRow selectedRow || Find<DataGridCell>(selectedRow) is not DataGridCell selectedCell || selectedCell.Background is not SolidColorBrush selectedBrush || selectedBrush.Color != ((SolidColorBrush)settings.FindResource("TrafficSelected")).Color)
                    throw new InvalidOperationException("Selected row background does not match readable theme");
                normal.IsEnabled=false;force.IsEnabled=false;
                var usageMenu=settings.CreateUsageMenu(trafficRows[0]);usageMenu.ApplyTemplate();Snap(usageMenu,"settings-right-click-menu",320,180);if(usageMenu.Items.Count!=4||((MenuItem)usageMenu.Items[2]).IsEnabled||((MenuItem)usageMenu.Items[3]).IsEnabled)throw new InvalidOperationException("Right click menu action guard");
                ((Button)settings.FindName("ProcessSettingsButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));if(tabs.SelectedIndex!=1)throw new InvalidOperationException("Process menu settings navigation");
                report.WriteLine("PASS transparent perimeter alpha, recycled grid, selected application menu and internal settings navigation");
                report.WriteLine("PASS default live table, H Suite final, Persian PID search, selection and read-only fixture");
                for(int i=1;i<tabs.Items.Count;i++){tabs.SelectedIndex=i;Snap(settings,"settings-tab-"+i,440,610);}
                var detail=new DetailWindow(null!,true);if(detail.FindName("ContentGrid") is Grid rows)foreach(var cell in rows.Children.OfType<TextBlock>().Where(x=>Grid.GetRow(x)<4)){int r=Grid.GetRow(cell);cell.Text=Grid.GetColumn(cell) switch{1=>"برنامه آزمایشی "+(r+1),3=>"240 KB/s",4=>"2.4 MB/s",_=>""};}Snap(detail,"detail",340,360);
                var history=new historyWindow(true){DataContext=new ModelHistory{MaxSpeed="4.6 MB/s",Daydownload="2.8 GB",Dayupload="320 MB",Monthdownload="12 GB",Monthupload="1.2 GB",Totaldownload="48 GB",Totalupload="6.5 GB"}};
                Snap(history,"history",340,365);
                var process=new ProcessDetailWindow(true);Value(process,"ProcessID","1234");Value(process,"ProcessName","برنامه آزمایشی");Value(process,"ProcessPath",@"C:\QA\sample.exe");Snap(process,"process",360,300);Snap(process,"process-wide",500,310);
                var monitor=new MonitorProcess(-1,true);Value(monitor,"Names","پردازش آزمایشی");Value(monitor,"down","2.4 MB/s");Value(monitor,"up","240 KB/s");Value(monitor,"down2","1.3 GB");Value(monitor,"up2","82 MB");Chart(monitor);Snap(monitor,"monitor",380,390);Snap(monitor,"monitor-wide",600,460);
                var welcome=new WelcomeWindow();Snap(welcome,"welcome",420,245);welcome.Fail(true);Snap(welcome,"welcome-failure",420,245);
                Snap(new Toster("نمونه اعلان افزایش سرعت شبکه",true),"toast",320,88);
                Snap(new TrafficAboutWindow("TrafficWatch",new Version(1,0)),"about",420,275);
                app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("Control/MenuThame.xaml",UriKind.Relative)});
                var menu=new ContextMenu{Style=(Style)app.FindResource("ContextMenuDarkOnly"),FlowDirection=direction};
                var menuStyle=(Style)app.FindResource("MenuItemDarkOnly");
                menu.Items.Add(new MenuItem{Header="پایش شبکه",Style=menuStyle});menu.Items.Add(new MenuItem{Header="تنظیمات و داشبورد",Style=menuStyle});menu.Items.Add(new MenuItem{Header="خروج",Style=menuStyle});
                menu.ApplyTemplate();Snap(menu,"tray-menu-preview",318,160);
                // Toast itself has a separate existing real-window fail-soft test.
                report.WriteLine("PASS fixture completed without live capture or settings initialization.");report.Flush();app.Shutdown(0);
            }
            catch(Exception ex){File.WriteAllText(Path.Combine(output,"error.txt"),ex.ToString());app.Shutdown(1);}
        }
    }
}
