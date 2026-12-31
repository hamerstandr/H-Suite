using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace H.Calendar;

public sealed class PrayerWidgetWindow : Window
{
    readonly TextBlock clock=Text("",36,true),date=Text("",16,true),city=Text("",13),next=Text("",16,true),status=Text("زمان‌ها محاسبهٔ تقریبی روش تهران‌اند",11);
    readonly System.Windows.Controls.Primitives.UniformGrid times=new(){Columns=3};
    readonly TextBlock[] values=new TextBlock[6];
    readonly Action<double,double> positionSaved;
    DateTime shownDate;
    string shownCity="";
    DateTimeOffset? nextInstant,lastUpdate;
    PrayerOccurrence? nextPrayer;
    public PrayerWidgetWindow(CalendarReminderSettings settings,Action open,Action hide,Action<bool> pin,Action<double,double> moved)
    {
        positionSaved=moved;Title="H.Calendar • ابزارک اوقات شرعی";Width=324;Height=AutoHeight;SizeToContent=SizeToContent.Height;
        ResizeMode=ResizeMode.NoResize;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ShowInTaskbar=false;ShowActivated=false;WindowStartupLocation=WindowStartupLocation.Manual;Topmost=settings.WidgetPinned;
        FlowDirection=FlowDirection.RightToLeft;Language=System.Windows.Markup.XmlLanguage.GetLanguage("fa-IR");FontFamily=H.UI.Typography.Default;
        UseLayoutRounding=true;SnapsToDevicePixels=true;H.UI.Glass.Attach(this,CalendarVisuals.Dark);CalendarVisuals.Apply(this);
        var surface=new Border{CornerRadius=new CornerRadius(22),BorderThickness=new Thickness(1),Padding=new Thickness(14),Margin=new Thickness(4)};
        surface.SetResourceReference(Border.BorderBrushProperty,"CalendarRim");
        surface.Background=SystemParameters.HighContrast?SystemColors.WindowBrush:new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(CalendarVisuals.Dark?"#F21A3046":"#FCF5FCFF"),
            (Color)ColorConverter.ConvertFromString(CalendarVisuals.Dark?"#F024455A":"#F9DFEFF7"),42);
        var panel=new StackPanel();surface.Child=panel;Content=surface;
        var bar=new DockPanel{LastChildFill=true,Margin=new Thickness(0,0,0,5)};
        var close=Button("×",hide,"پنهان‌کردن ابزارک");close.Width=38;DockPanel.SetDock(close,Dock.Left);bar.Children.Add(close);
        var title=Text("تقویم در یک نگاه",16,true);title.Padding=new Thickness(4,8,4,6);title.Cursor=Cursors.SizeAll;title.Focusable=true;
        AutomationProperties.SetName(title,"عنوان ابزارک، برای جابه‌جایی بکشید یا کلید جهت‌نما");
        title.MouseLeftButtonDown+=(_,e)=>{if(e.LeftButton==MouseButtonState.Pressed)try{DragMove();PersistPosition();}catch(InvalidOperationException){}};
        title.KeyDown+=(_,e)=>{double x=Left,y=Top;switch(e.Key){case Key.Left:x-=12;break;case Key.Right:x+=12;break;case Key.Up:y-=12;break;case Key.Down:y+=12;break;default:return;}Left=x;Top=y;PersistPosition();e.Handled=true;};
        bar.Children.Add(title);panel.Children.Add(bar);
        clock.FlowDirection=FlowDirection.LeftToRight;clock.TextAlignment=TextAlignment.Center;panel.Children.Add(clock);
        date.TextAlignment=TextAlignment.Center;panel.Children.Add(date);
        city.TextAlignment=TextAlignment.Center;panel.Children.Add(city);
        var highlight=new Border{CornerRadius=new CornerRadius(12),Margin=new Thickness(0,6,0,6),Padding=new Thickness(7),Child=next};
        highlight.SetResourceReference(Border.BackgroundProperty,"CalendarToday");panel.Children.Add(highlight);
        for(int i=0;i<6;i++)
        {
            var cell=new Border{CornerRadius=new CornerRadius(9),Margin=new Thickness(2),Padding=new Thickness(5)};
            cell.SetResourceReference(Border.BackgroundProperty,"CalendarControl");
            var column=new StackPanel();
            var label=Text(CalendarPrayerTimes.Labels[i],10);label.TextAlignment=TextAlignment.Center;column.Children.Add(label);
            values[i]=Text("—",16,true);values[i].FlowDirection=FlowDirection.LeftToRight;values[i].TextAlignment=TextAlignment.Center;column.Children.Add(values[i]);
            cell.Child=column;times.Children.Add(cell);
        }
        panel.Children.Add(times);panel.Children.Add(status);
        var buttons=new Grid();buttons.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});buttons.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        buttons.Children.Add(Button("باز کردن تقویم",open));var pinBox=new CheckBox{Content="همیشه روی پنجره‌ها",IsChecked=settings.WidgetPinned,Margin=new Thickness(4),VerticalAlignment=VerticalAlignment.Center};
        pinBox.SetResourceReference(Control.ForegroundProperty,"CalendarInk");AutomationProperties.SetName(pinBox,"نگه‌داشتن ابزارک بالای پنجره‌ها");pinBox.Click+=(_,_)=>{Topmost=pinBox.IsChecked==true;pin(Topmost);};
        Grid.SetColumn(pinBox,1);buttons.Children.Add(pinBox);panel.Children.Add(buttons);
        var area=SystemParameters.WorkArea;Left=settings.WidgetX??area.Right-Width-16;Top=settings.WidgetY??area.Top+18;
        Loaded+=(_,_)=>ClampPosition();DpiChanged+=(_,_)=>Dispatcher.BeginInvoke(new Action(ClampPosition));
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        Closed+=(_,_)=>Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChanged;
        Update(DateTimeOffset.UtcNow,CalendarPrayerTimes.Cities.First(c=>c.Name==settings.Validated().City));
    }
    const double AutoHeight=double.NaN;
    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect {public int left,top,right,bottom;}
    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo {public uint size;public NativeRect screen,work;public uint flags;}
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="GetMonitorInfoW")] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo info);
    void DisplayChanged(object? sender,EventArgs e){if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(ClampPosition));}
    void ClampPosition()
    {
        // Real current/nearest monitor work area, not the bounding box of disconnected screens.
        Rect area=SystemParameters.WorkArea;
        try{
            var hwnd=new WindowInteropHelper(this).Handle;var info=new MonitorInfo{size=(uint)Marshal.SizeOf<MonitorInfo>()};
            if(hwnd!=IntPtr.Zero&&GetMonitorInfo(MonitorFromWindow(hwnd,2),ref info)){
                var transform=HwndSource.FromHwnd(hwnd)?.CompositionTarget?.TransformFromDevice??Matrix.Identity;
                var tl=transform.Transform(new Point(info.work.left,info.work.top));var br=transform.Transform(new Point(info.work.right,info.work.bottom));
                area=new Rect(tl,br);
            }
        }catch(InvalidOperationException){}
        var height=double.IsFinite(ActualHeight)&&ActualHeight>0?ActualHeight:400;
        Left=Math.Clamp(Left,area.Left,Math.Max(area.Left,area.Right-Width));Top=Math.Clamp(Top,area.Top,Math.Max(area.Top,area.Bottom-height));
    }
    void PersistPosition(){ClampPosition();positionSaved(Left,Top);}
    static TextBlock Text(string value,double size,bool emphasis=false)
    {
        var t=new TextBlock{Text=value,FontSize=size,FontWeight=emphasis?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,2)};
        t.SetResourceReference(FrameworkElement.StyleProperty,emphasis?"CalendarText":"CalendarSecondary");return t;
    }
    static Button Button(string text,Action click,string? name=null)
    {
        var b=new Button{Content=text,MinHeight=34,Padding=new Thickness(7,4,7,4)};b.SetResourceReference(FrameworkElement.StyleProperty,"CalendarButton");b.Click+=(_,_)=>click();AutomationProperties.SetName(b,name??text);return b;
    }
    public void Update(DateTimeOffset utc,CalendarPrayerTimes.City selected)
    {
        if(lastUpdate is DateTimeOffset previous&&utc<previous)nextInstant=null;lastUpdate=utc;
        var iran=CalendarPrayerTimes.IranLocal(utc);
        if(iran==null){clock.Text="—";date.Text="منطقه زمانی ایران در سیستم در دسترس نیست";next.Text="اوقات شرعی در دسترس نیست";return;}
        clock.Text=CalendarData.Fa(iran.Value.ToString("HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture));
        if(shownDate!=iran.Value.Date||shownCity!=selected.Name)
        {
            shownDate=iran.Value.Date;shownCity=selected.Name;date.Text=CalendarData.Persian(shownDate);
            city.Text=selected.Name+" • ساعت ایران";nextInstant=null;var current=CalendarPrayerTimes.Calculate(shownDate,selected);
            for(int i=0;i<6;i++)values[i].Text=CalendarPrayerTimes.Display(current[i]);
        }
        if(nextInstant==null||nextInstant<=utc)
        {
            nextPrayer=CalendarPrayerTimes.Next(utc,selected);nextInstant=nextPrayer?.Instant;
        }
        if(nextPrayer is { } occurrence&&nextInstant>utc)
        {
            var remaining=occurrence.Instant-utc;next.Text="وقت بعدی: "+occurrence.Name+" • "+CalendarPrayerTimes.Display(occurrence.Instant)
                +"\n"+CalendarData.Fa(Math.Max(0,(int)remaining.TotalHours))+":"+CalendarData.Fa(remaining.Minutes.ToString("00"))+" مانده";
        }
        else next.Text="وقت بعدی در دسترس نیست";
    }
}
