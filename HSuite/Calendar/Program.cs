using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using H.Core;
namespace H.Calendar;
public static class Program
{
    [STAThread] public static void Main(string[] args)
    {
        if(args.Length>=2&&args[0]=="--test-layout"){CalendarLayoutFixture.Run(args[1],args.Contains("--ltr"));return;}
        using var instance=H.Core.SingleInstance.TryEnter("calendar",out var registration);
        if(instance==null){if(registration==H.Core.SingleInstance.Registration.Unavailable)H.UI.WindowActivation.ReportUnavailable();return;}
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        H.UI.Glass.Install(CalendarVisuals.Dark);
        var store=new CalendarStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","Calendar","events.json"));
        var window=new CalendarWindow(store);
        instance.Listen(()=>window.Dispatcher.BeginInvoke(new Action(()=>H.UI.WindowActivation.Show(window))));
        app.Run(window);
    }
}
public sealed class CalendarWindow : Window
{
    readonly CalendarStore store;
    readonly CalendarWindowsIntegration windowsIntegration;
    readonly OccasionCache remoteCache;
    readonly Dictionary<int,OccasionSnapshot?> snapshots=new();
    readonly System.Threading.CancellationTokenSource fetchCancellation=new();
    readonly System.Windows.Threading.DispatcherTimer refreshTimer=new(){Interval=TimeSpan.FromHours(1)};
    readonly TextBlock syncStatus=new(){TextWrapping=TextWrapping.Wrap,FontSize=12};
    readonly CheckBox autoRefresh=new(){Content="به‌روزرسانی خودکار مناسبت‌ها"};
    Button? refreshButton;
    bool syncing,closed;
    DateTimeOffset lastAttempt=DateTimeOffset.MinValue;
    List<CalendarEntry> entries=[];
    bool writable=true;
    DateTime now=DateTime.Today, selected=DateTime.Today;
    int year,month;
    readonly UniformGrid cards=new(){Columns=7};
    readonly TextBlock header=new(){FontSize=24,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center};
    readonly TextBlock provenance=new(){TextWrapping=TextWrapping.Wrap,FontSize=12};
    readonly TextBlock details=new(){FontSize=17,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
    readonly StackPanel occasions=new();
    readonly CalendarDashboard dashboard=new();
    readonly CalendarReminderStore reminderStore;
    CalendarReminderSettings reminderSettings;
    readonly bool live;
    PrayerWidgetWindow? widget;
    CalendarPrayerAlerts? alerts;
    readonly System.Windows.Threading.DispatcherTimer prayerTimer=new(){Interval=TimeSpan.FromSeconds(1)};
    readonly TextBlock reminderStatus=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
    readonly TextBlock audioLabel=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
    readonly TextBlock volumeLabel=new(){FontSize=12};
    readonly CheckBox widgetCheck=new(){Content="نمایش ابزارک روی میزکار"},alarmCheck=new(){Content="اعلان اذان هنگام اجرای تقویم"},audioCheck=new(){Content="پخش فایل صوتی انتخاب‌شده"};
    readonly CheckBox morningCheck=new(){Content="صبح"},noonCheck=new(){Content="ظهر"},eveningCheck=new(){Content="مغرب"};
    readonly Slider volumeSlider=new(){Minimum=0,Maximum=1,TickFrequency=.05,IsSnapToTickEnabled=true,MinWidth=120};
    bool syncingReminderControls;
    readonly System.Windows.Threading.DispatcherTimer clockTimer=new(){Interval=TimeSpan.FromSeconds(1)};
    readonly TextBlock prayerDate=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
    readonly ComboBox cityPicker=new(){ItemsSource=CalendarPrayerTimes.Cities,SelectedIndex=0,MinWidth=104};
    readonly UniformGrid prayerGrid=new(){Columns=2};
    readonly ListBox list=new(){MaxHeight=154,MinHeight=62};
    readonly TextBox title=new(){MaxLength=160,MinHeight=36};
    readonly TextBox note=new(){AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MaxLength=4000,MinHeight=65,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly CheckBox isNote=new(){Content="یادداشت (به‌جای رویداد)"};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    readonly CheckBox national=new(){Content="ملی",IsChecked=true},religious=new(){Content="مذهبی",IsChecked=true};
    Guid? editing;
    bool restoringSelection;
    readonly Func<bool>? confirmDiscard;
    readonly Func<SaveFileDialog,bool>? exportDialog;
    static TextBlock Label(string text,int size=14,bool secondary=false)
    {
        var label=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,4)};
        label.SetResourceReference(FrameworkElement.StyleProperty,secondary?"CalendarSecondary":"CalendarText");return label;
    }
    static Button Btn(string text,Action action,bool primary=false)
    {
        var b=new Button{Content=text};
        b.SetResourceReference(FrameworkElement.StyleProperty,primary?"CalendarPrimary":"CalendarButton");
        b.Click+=(_,_)=>action();AutomationProperties.SetName(b,text);return b;
    }
    static Border Card(UIElement child)
    {
        var box=new Border{CornerRadius=new CornerRadius(20),BorderThickness=new Thickness(1),Padding=new Thickness(14),Margin=new Thickness(4),Child=child};
        box.SetResourceReference(Border.BackgroundProperty,"CalendarSurface");box.SetResourceReference(Border.BorderBrushProperty,"CalendarRim");return box;
    }
    static void StyleText(TextBlock text,bool secondary=false)=>text.SetResourceReference(FrameworkElement.StyleProperty,secondary?"CalendarSecondary":"CalendarText");
    static void StyleCheck(CheckBox check){check.SetResourceReference(Control.ForegroundProperty,"CalendarInk");check.Margin=new Thickness(6,5,6,4);check.VerticalAlignment=VerticalAlignment.Center;}
    readonly Grid workspace=new();
    Border? calendarCard,editorCard;
    bool? layoutWide;
    public void SetResponsiveLayout(double width)
    {
        bool wide=width>=780;
        if(layoutWide==wide)return;layoutWide=wide;
        workspace.ColumnDefinitions.Clear();workspace.RowDefinitions.Clear();
        workspace.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(wide?1.15:1,GridUnitType.Star)});
        if(wide)workspace.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        workspace.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        if(!wide)workspace.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        if(editorCard!=null){Grid.SetColumn(editorCard,wide?1:0);Grid.SetRow(editorCard,wide?0:1);}
    }
    public CalendarWindow(CalendarStore store,bool reportStatus=true) : this(store,reportStatus,null) {}
    internal CalendarWindow(CalendarStore store,bool reportStatus,Func<bool>? confirmDiscard,Func<SaveFileDialog,bool>? exportDialog=null)
    {
        this.store=store;this.confirmDiscard=confirmDiscard;this.exportDialog=exportDialog;live=reportStatus;remoteCache=new OccasionCache(store.OccasionsFolder);
        reminderStore=new CalendarReminderStore(Path.Combine(Path.GetDirectoryName(store.OccasionsFolder)!,"prayer-settings.json"));
        reminderSettings=reminderStore.Load();cityPicker.SelectedItem=CalendarPrayerTimes.Cities.First(c=>c.Name==reminderSettings.City);
        Title="H.Calendar • تقویم و برنامه‌ریزی";
        Width=940;Height=760;MinWidth=420;MinHeight=510;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FlowDirection=reportStatus&&!File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","studio-rtl.optin"))?FlowDirection.LeftToRight:FlowDirection.RightToLeft;Language=System.Windows.Markup.XmlLanguage.GetLanguage("fa-IR");FontFamily=H.UI.Typography.Default;
        Icon=new BitmapImage(new Uri("pack://application:,,,/H.Calendar;component/calendar.ico"));Foreground=Brushes.White;UseLayoutRounding=true;SnapsToDevicePixels=true;
        H.UI.Glass.Attach(this,CalendarVisuals.Dark);CalendarVisuals.Apply(this);
        TaskbarItemInfo=new System.Windows.Shell.TaskbarItemInfo{Description=Title};
        StyleText(header);StyleText(provenance,true);StyleText(details);StyleText(status,true);StyleText(syncStatus,true);StyleText(reminderStatus,true);StyleText(audioLabel,true);StyleText(volumeLabel,true);AutomationProperties.SetLiveSetting(reminderStatus,AutomationLiveSetting.Polite);
        title.SetResourceReference(FrameworkElement.StyleProperty,"CalendarInput");note.SetResourceReference(FrameworkElement.StyleProperty,"CalendarInput");
        list.SetResourceReference(FrameworkElement.StyleProperty,"CalendarList");StyleCheck(isNote);StyleCheck(national);StyleCheck(religious);StyleCheck(autoRefresh);
        AutomationProperties.SetName(title,"عنوان رویداد یا یادداشت");AutomationProperties.SetName(note,"توضیحات رویداد یا یادداشت");
        (year,month,_)=CalendarData.Parts(now);
        try{entries=store.Load();}catch(Exception){writable=false;status.Text="فایل تقویم قابل خواندن نیست؛ برای حفظ داده‌ها امکان تغییر موقتاً غیرفعال شد.";}
        var panel=new StackPanel{Margin=new Thickness(10)};
        panel.Children.Add(dashboard);panel.Children.Add(workspace);
        var nav=new DockPanel{FlowDirection=FlowDirection.RightToLeft,Margin=new Thickness(0,0,0,5)};header.FontSize=22;header.VerticalAlignment=VerticalAlignment.Center;
        var prev=Btn("ماه قبل",()=>Move(-1));var next=Btn("ماه بعد",()=>Move(1));
        DockPanel.SetDock(prev,Dock.Right);DockPanel.SetDock(next,Dock.Left);nav.Children.Add(prev);nav.Children.Add(next);nav.Children.Add(header);
        var filters=new WrapPanel();filters.Children.Add(Btn("امروز",()=>{if(selected!=DateTime.Today&&!CanLeaveDraft())return;bool same=selected==DateTime.Today;selected=now=DateTime.Today;(year,month,_)=CalendarData.Parts(now);Render(same);}));
        filters.Children.Add(Btn("ابزارک میزکار",()=>SaveReminder(reminderSettings with {WidgetEnabled=!reminderSettings.WidgetEnabled})));filters.Children.Add(national);filters.Children.Add(religious);national.Click+=(_,_)=>Render(true);religious.Click+=(_,_)=>Render(true);
        var calendar=new StackPanel{FlowDirection=FlowDirection.RightToLeft};calendar.Children.Add(nav);calendar.Children.Add(filters);
        var weekdays=new UniformGrid{Columns=7};
        foreach(var day in new[]{"ش","ی","د","س","چ","پ","ج"}){var weekday=Label(day,13,true);weekday.FontWeight=FontWeights.SemiBold;weekday.TextAlignment=TextAlignment.Center;weekdays.Children.Add(weekday);}
        calendar.Children.Add(weekdays);calendar.Children.Add(cards);
        calendar.Children.Add(Label("• رویداد شخصی / مناسبت   |   دایره: انتخاب / امروز",11,true));calendar.Children.Add(provenance);
        var syncRow=new WrapPanel();refreshButton=Btn("به‌روزرسانی مناسبت‌ها",()=>_ = RefreshOccasions(true));syncRow.Children.Add(refreshButton);autoRefresh.IsChecked=remoteCache.AutoEnabled;syncRow.Children.Add(autoRefresh);calendar.Children.Add(syncRow);calendar.Children.Add(syncStatus);calendarCard=Card(calendar);workspace.Children.Add(calendarCard);
        autoRefresh.Click+=(_,_)=>{try{remoteCache.AutoEnabled=autoRefresh.IsChecked==true;if(remoteCache.AutoEnabled)_=RefreshOccasions(false);}catch(Exception){autoRefresh.IsChecked=remoteCache.AutoEnabled;syncStatus.Text="ذخیره تنظیم به‌روزرسانی ممکن نیست.";}};
        var editor=new StackPanel{FlowDirection=FlowDirection.RightToLeft};var editorTitle=Label("برنامهٔ روز",21);editorTitle.FontWeight=FontWeights.Bold;editor.Children.Add(editorTitle);editor.Children.Add(details);editor.Children.Add(occasions);
        editor.Children.Add(PrayerPanel());
        windowsIntegration=new CalendarWindowsIntegration(this,store,()=>entries,reportStatus,()=>{
            CalendarPrayerTimes.RefreshIranTimeZone();alerts?.ResetForClock(reminderSettings,ReminderCity());dashboard.Update(DateTime.Now);
        });editor.Children.Add(windowsIntegration.Panel);
        editor.Children.Add(Label("رویدادها و یادداشت‌های این روز"));editor.Children.Add(list);AutomationProperties.SetName(list,"رویدادها و یادداشت‌های این روز");list.SelectionChanged+=(_,_)=>SelectEntry();
        editor.Children.Add(Label("عنوان"));editor.Children.Add(title);editor.Children.Add(Label("توضیحات / یادداشت"));editor.Children.Add(note);editor.Children.Add(isNote);
        var actions=new WrapPanel();actions.Children.Add(Btn("جدید",()=>{if(CanLeaveDraft())Clear();}));actions.Children.Add(Btn("ذخیره",Save,true));actions.Children.Add(Btn("حذف",Delete));actions.Children.Add(Btn("افزودن به تودو",Export));
        editor.Children.Add(actions);editor.Children.Add(status);editorCard=Card(editor);workspace.Children.Add(editorCard);
        Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        SetResponsiveLayout(Width);SizeChanged+=(_,_)=>SetResponsiveLayout(ActualWidth);
        if(reportStatus){var pub=new CompanionStatus.Publisher("calendar",()=>entries.Count(x=>x.Day==DateTime.Today));Closed+=(_,_)=>pub.Dispose();}
        Render();
        clockTimer.Tick+=(_,_)=>{dashboard.Update(DateTime.Now);if(now!=DateTime.Today){now=DateTime.Today;Render(true);}};
        if(reportStatus){Loaded+=(_,_)=>clockTimer.Start();IsVisibleChanged+=(_,_)=>clockTimer.IsEnabled=IsVisible;}
        if(reportStatus){Loaded+=(_,_)=>{refreshTimer.Start();_=RefreshOccasions(false);};refreshTimer.Tick+=(_,_)=>_ = RefreshOccasions(false);}
        if(reportStatus)
        {
            Loaded+=(_,_)=>{alerts=new CalendarPrayerAlerts(this,SetReminderStatus);ApplyReminderRuntime();prayerTimer.Start();};
            prayerTimer.Tick+=(_,_)=>{
                var current=DateTimeOffset.UtcNow;var city=ReminderCity();widget?.Update(current,city);alerts?.Tick(current,city,reminderSettings);
            };
        }
        Closing+=(_,e)=>{if(!CanLeaveDraft())e.Cancel=true;};
        Closed+=(_,_)=>{closed=true;clockTimer.Stop();refreshTimer.Stop();prayerTimer.Stop();fetchCancellation.Cancel();alerts?.Dispose();
            var old=widget;widget=null;old?.Close();};
    }
    OccasionSnapshot? Snapshot(int y){if(!snapshots.TryGetValue(y,out var s)){s=remoteCache.Load(y,DateTimeOffset.UtcNow);snapshots[y]=s;}return s;}
    IEnumerable<Occasion> DayEvents(int y,int m,int d)=>Snapshot(y) is { } s?s.Events.Where(x=>x.Month==m&&x.Day==d):CalendarData.Occasions(y,m,d);
    async Task RefreshOccasions(bool manual)
    {
        if(closed||syncing)return;
        var current=DateTimeOffset.UtcNow;var y=AnnualOccasionCrawler.TehranYear(current);
        if(!manual&&(!remoteCache.AutoEnabled||!remoteCache.Due(y,current)))return;
        if(current-lastAttempt<TimeSpan.FromMinutes(manual?1:6*60)){if(manual)syncStatus.Text="لطفاً کمی بعد دوباره تلاش کنید.";return;}
        lastAttempt=current;syncing=true;if(refreshButton!=null)refreshButton.IsEnabled=false;syncStatus.Text="در حال دریافت مناسبت‌های سال جاری ایران…";
        using var requestTimeout=System.Threading.CancellationTokenSource.CreateLinkedTokenSource(fetchCancellation.Token);requestTimeout.CancelAfter(TimeSpan.FromSeconds(25));
        try{
            var s=await AnnualOccasionCrawler.FetchAsync(current,requestTimeout.Token);
            if(closed)return;remoteCache.Save(s,DateTimeOffset.UtcNow);snapshots[s.Year]=s;
            syncStatus.Text=$"{CalendarData.Fa(s.Events.Length)} مناسبت سال {CalendarData.Fa(s.Year)} دریافت شد. داده شخصی ارسال نشد.";
            Render(true);
        }catch(Exception){if(!closed)syncStatus.Text="دریافت ناموفق بود. آخرین داده معتبر یا تقویم همراه برنامه حفظ شد.";}
        finally{syncing=false;if(!closed&&refreshButton!=null)refreshButton.IsEnabled=true;}
    }
    IEnumerable<Occasion> VisibleEvents(int y,int m,int d)=>DayEvents(y,m,d).Where(x=>x.Religious?religious.IsChecked==true:national.IsChecked==true);
    void Move(int direction){var d=CalendarData.Date(year,month,1).AddDays(direction<0?-1:CalendarData.Days(year,month));var p=CalendarData.Parts(d);if(p.Year<1300||p.Year>1578||!CanLeaveDraft())return;year=p.Year;month=p.Month;selected=CalendarData.Date(year,month,1);Render();}
    void Render(bool preserveEditor=false)
    {
        header.Text=CalendarData.Months[month-1]+" "+CalendarData.Fa(year);
        if(Snapshot(year) is { } snap)provenance.Text=$"داده تکمیلی Time.ir | آخرین دریافت: {CalendarData.Persian(snap.UpdatedUtc.LocalDateTime.Date)} | مرجع رسمی: مرکز تقویم دانشگاه تهران (calendar.ut.ac.ir). داده آنلاین جایگزین اعلام رسمی نیست.";
        else provenance.Text=CalendarData.HasOfficialYear(year)?"مناسبت‌های منتخب از تقویم رسمی ایران؛ تاریخ‌های قمری مطابق نسخه رسمی سال "+CalendarData.Fa(year)+" (ممکن است اعلام رسمی بعدی تغییر دهد).":"این سال فاقد بسته رسمی مناسبت‌های قمری است. فقط مناسبت‌های ثابت شمسی نمایش داده می‌شود؛ تعطیلی‌ها نیازمند تأیید رسمی‌اند.";
        cards.Children.Clear();int lead=((int)CalendarData.Date(year,month,1).DayOfWeek+1)%7;
        for(int i=0;i<lead;i++)cards.Children.Add(new Border());
        for(int d=1;d<=CalendarData.Days(year,month);d++)
        {
            var date=CalendarData.Date(year,month,d);var ev=VisibleEvents(year,month,d).ToList();var cnt=entries.Count(x=>x.Day==date);
            var holiday=DayEvents(year,month,d).Any(x=>x.Holiday)||date.DayOfWeek==DayOfWeek.Friday;
            bool isSelected=date==selected,isToday=date==now;
            var b=Btn(CalendarData.Fa(d),()=>SelectDay(date),isSelected);
            b.Tag=date;
            b.MinWidth=28;b.MinHeight=43;b.Padding=new Thickness(2);b.Margin=new Thickness(2);
            b.SetResourceReference(Control.BackgroundProperty,CalendarVisuals.DayBackground(isSelected,isToday,holiday));
            b.SetResourceReference(Control.ForegroundProperty,CalendarVisuals.DayInk(isSelected,holiday));
            if(isToday||isSelected){b.SetResourceReference(Control.BorderBrushProperty,"PrimaryBrush");b.BorderThickness=new Thickness(2);}
            b.SetResourceReference(FrameworkElement.StyleProperty,"CalendarDay");
            // The hit target remains rectangular and accessible; only the marker is circular.
            var dayContent=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var circle=new Grid{Width=31,Height=31,HorizontalAlignment=HorizontalAlignment.Center};
            var disk=new System.Windows.Shapes.Ellipse{StrokeThickness=isToday&&!isSelected?1.6:0};
            if(isSelected||isToday)disk.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,CalendarVisuals.DayBackground(isSelected,isToday,holiday));
            if(isToday)disk.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"PrimaryBrush");
            circle.Children.Add(disk);
            var number=new TextBlock{Text=CalendarData.Fa(d),TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=15,FontWeight=isSelected||isToday?FontWeights.Bold:FontWeights.SemiBold};
            circle.Children.Add(number);dayContent.Children.Add(circle);
            var marks=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Height=5};
            if(cnt>0){var dot=new System.Windows.Shapes.Ellipse{Width=4,Height=4,Margin=new Thickness(1,0,1,0)};dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"CalendarInk");marks.Children.Add(dot);}
            if(ev.Count>0){var dot=new System.Windows.Shapes.Ellipse{Width=4,Height=4,Margin=new Thickness(1,0,1,0)};dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,holiday?"CalendarHolidayInk":"CalendarEventDot");marks.Children.Add(dot);}
            dayContent.Children.Add(marks);
            b.Content=dayContent;
            var tooltip=CalendarData.Persian(date)+(isToday?" • امروز":"")+(holiday?" • تعطیل":"")+(cnt>0?" • "+CalendarData.Fa(cnt)+" رویداد یا یادداشت":"")+(ev.Count>0?" • "+string.Join("، ",ev.Select(x=>x.Title)):"");
            b.ToolTip=tooltip;AutomationProperties.SetName(b,tooltip);cards.Children.Add(b);
        }
        RenderDetails(preserveEditor);windowsIntegration.RefreshEntries();
    }
    bool HasDraft()
    {
        if(editing is Guid id && entries.FirstOrDefault(e=>e.Id==id) is CalendarEntry item)
            return title.Text!=item.Title||note.Text!=item.Note||(isNote.IsChecked==true)!=item.IsNote;
        return !string.IsNullOrWhiteSpace(title.Text)||!string.IsNullOrWhiteSpace(note.Text)||isNote.IsChecked==true;
    }
    bool CanLeaveDraft()=>!HasDraft()||(confirmDiscard?.Invoke()??(MessageBox.Show(this,"تغییرات ذخیره نشده‌اند. بدون ذخیره ادامه می‌دهید؟","تغییرات ذخیره‌نشده",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes));
    void SelectEntry()
    {
        if(restoringSelection || list.SelectedItem is not CalendarEntry item || item.Id==editing)return;
        if(!CanLeaveDraft())
        {
            restoringSelection=true;
            try{list.SelectedItem=list.Items.OfType<CalendarEntry>().FirstOrDefault(x=>x.Id==editing);}
            finally{restoringSelection=false;}
            return;
        }
        editing=item.Id;title.Text=item.Title;note.Text=item.Note;isNote.IsChecked=item.IsNote;
    }
    void SelectDay(DateTime date)
    {
        if(date==selected)return;
        if(!CanLeaveDraft())return;
        bool restoreFocus=cards.IsKeyboardFocusWithin;
        selected=date;Render();
        if(restoreFocus)
            Dispatcher.BeginInvoke(new Action(()=>cards.Children.OfType<Button>().FirstOrDefault(b=>Equals(b.Tag,date))?.Focus()),System.Windows.Threading.DispatcherPriority.Input);
    }
    void RenderDetails(bool preserveEditor=false)
    {
        details.Text=CalendarData.Persian(selected)+" | "+selected.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        var p=CalendarData.Parts(selected);occasions.Children.Clear();
        foreach(var x in VisibleEvents(p.Year,p.Month,p.Day)){var row=Label((x.Holiday?"تعطیل • ":"مناسبت • ")+x.Title,13);if(x.Holiday)row.SetResourceReference(TextBlock.ForegroundProperty,"CalendarHolidayInk");occasions.Children.Add(row);}
        UpdatePrayer();
        if(!preserveEditor){list.ItemsSource=entries.Where(x=>x.Day==selected).OrderBy(x=>x.Title).ToList();Clear();}
    }
    FrameworkElement PrayerPanel()
    {
        var panel=new StackPanel{Margin=new Thickness(0,8,0,10)};
        var top=new DockPanel{LastChildFill=true};cityPicker.Margin=new Thickness(0,2,6,2);
        cityPicker.SetResourceReference(Control.ForegroundProperty,SystemColors.WindowTextBrushKey);
        cityPicker.SetResourceReference(Control.BackgroundProperty,SystemColors.WindowBrushKey);
        cityPicker.SetResourceReference(Control.BorderBrushProperty,"CalendarRim");
        AutomationProperties.SetName(cityPicker,"شهر اوقات شرعی");
        DockPanel.SetDock(cityPicker,Dock.Left);top.Children.Add(cityPicker);
        var caption=Label("اوقات شرعی",16);caption.FontWeight=FontWeights.SemiBold;top.Children.Add(caption);panel.Children.Add(top);
        StyleText(prayerDate,true);panel.Children.Add(prayerDate);panel.Children.Add(prayerGrid);
        var notice=Label("محاسبات تقریبی • روش تهران (۱۷٫۷° صبح، ۴٫۵° مغرب) • ساعت ایران؛ با تقویم رسمی و نظر مرجع تطبیق دهید.",11,true);panel.Children.Add(notice);
        cityPicker.SelectionChanged+=(_,_)=>{if(!syncingReminderControls&&cityPicker.SelectedItem is CalendarPrayerTimes.City city)SaveReminder(reminderSettings with {City=city.Name});UpdatePrayer();};
        panel.Children.Add(ReminderSettingsPanel());
        var card=Card(panel);card.Padding=new Thickness(9);card.Margin=new Thickness(0,4,0,6);return card;
    }
    void UpdatePrayer()
    {
        if(cityPicker.SelectedItem is not CalendarPrayerTimes.City city)return;
        prayerDate.Text=city.Name+" | "+CalendarData.Persian(selected);
        prayerGrid.Children.Clear();var times=CalendarPrayerTimes.Calculate(selected,city);
        for(int i=0;i<times.Length;i++){
            var tile=new Border{Padding=new Thickness(7,5,7,5),Margin=new Thickness(2),CornerRadius=new CornerRadius(8)};
            tile.SetResourceReference(Border.BackgroundProperty,"CalendarControl");
            var row=new DockPanel{LastChildFill=true};
            var time=Label(CalendarPrayerTimes.Display(times[i]),16);time.FontWeight=FontWeights.Bold;time.FlowDirection=FlowDirection.LeftToRight;
            DockPanel.SetDock(time,Dock.Right);row.Children.Add(time);row.Children.Add(Label(CalendarPrayerTimes.Labels[i],11,true));
            tile.Child=row;prayerGrid.Children.Add(tile);
        }
    }
    CalendarPrayerTimes.City ReminderCity()=>CalendarPrayerTimes.Cities.First(c=>c.Name==reminderSettings.City);
    FrameworkElement ReminderSettingsPanel()
    {
        var panel=new StackPanel{Margin=new Thickness(2,4,2,2)};
        foreach(var check in new[]{widgetCheck,alarmCheck,audioCheck,morningCheck,noonCheck,eveningCheck})StyleCheck(check);
        panel.Children.Add(widgetCheck);panel.Children.Add(Label("ابزارک فشرده • ساعت ایران، تاریخ و اوقات شرعی • با کشیدن عنوان جابه‌جا می‌شود.",11,true));
        panel.Children.Add(alarmCheck);
        var prayerChoices=new WrapPanel();prayerChoices.Children.Add(morningCheck);prayerChoices.Children.Add(noonCheck);prayerChoices.Children.Add(eveningCheck);panel.Children.Add(prayerChoices);
        panel.Children.Add(audioCheck);panel.Children.Add(audioLabel);
        var fileActions=new WrapPanel();fileActions.Children.Add(Btn("انتخاب فایل صوتی محلی",PickPrayerAudio));fileActions.Children.Add(Btn("پیش‌شنوی",()=>{if(live)alerts?.Preview(reminderSettings);}));
        fileActions.Children.Add(Btn("توقف صدا",()=>alerts?.Stop("پخش متوقف شد.")));fileActions.Children.Add(Btn("پاک‌کردن انتخاب",()=>SaveReminder(reminderSettings with {AudioFile="",AudioEnabled=false})));panel.Children.Add(fileActions);
        panel.Children.Add(Label("بلندی صدای برنامه (صدای ویندوز تغییر نمی‌کند)",12,true));
        AutomationProperties.SetName(volumeSlider,"بلندی صدای اذان");panel.Children.Add(volumeSlider);panel.Children.Add(volumeLabel);
        panel.Children.Add(Label("اعلان‌ها و صدا فقط هنگام اجرای تقویم و برای شهر ثابت تنظیم‌شده؛ نه روز انتخابی. اعلان و صدا پیش‌فرض خاموش‌اند. صدای واقعی در برنامه همراه نیست؛ فایل محلی مجاز خود را انتخاب کنید.",11,true));
        panel.Children.Add(reminderStatus);
        widgetCheck.Click+=(_,_)=>SaveReminder(reminderSettings with {WidgetEnabled=widgetCheck.IsChecked==true});
        alarmCheck.Click+=(_,_)=>SaveReminder(reminderSettings with {AlertsEnabled=alarmCheck.IsChecked==true});
        audioCheck.Click+=(_,_)=>SaveReminder(reminderSettings with {AudioEnabled=audioCheck.IsChecked==true});
        foreach(var check in new[]{morningCheck,noonCheck,eveningCheck})
            check.Click+=(_,_)=>SaveReminder(reminderSettings with {PrayerMask=(morningCheck.IsChecked==true?1:0)|(noonCheck.IsChecked==true?2:0)|(eveningCheck.IsChecked==true?4:0)});
        volumeSlider.ValueChanged+=(_,_)=>{if(!syncingReminderControls)SaveReminder(reminderSettings with {Volume=volumeSlider.Value});};
        RefreshReminderControls();
        var expander=new Expander{Header="ابزارک میزکار و اعلان اذان",IsExpanded=false,Content=panel,Margin=new Thickness(0,6,0,2)};
        expander.SetResourceReference(Control.ForegroundProperty,"CalendarInk");AutomationProperties.SetName(expander,"تنظیمات ابزارک و اذان");return expander;
    }
    void RefreshReminderControls()
    {
        syncingReminderControls=true;
        widgetCheck.IsChecked=reminderSettings.WidgetEnabled;alarmCheck.IsChecked=reminderSettings.AlertsEnabled;audioCheck.IsChecked=reminderSettings.AudioEnabled;
        audioCheck.IsEnabled=reminderSettings.AudioFile.Length>0;
        morningCheck.IsChecked=(reminderSettings.PrayerMask&1)!=0;noonCheck.IsChecked=(reminderSettings.PrayerMask&2)!=0;eveningCheck.IsChecked=(reminderSettings.PrayerMask&4)!=0;
        cityPicker.SelectedItem=ReminderCity();volumeSlider.Value=reminderSettings.Volume;
        volumeLabel.Text=CalendarData.Fa((int)Math.Round(reminderSettings.Volume*100))+" درصد";
        audioLabel.Text=reminderSettings.AudioFile.Length==0?"هنوز فایل صوتی انتخاب نشده است.":"فایل انتخابی: "+Path.GetFileName(reminderSettings.AudioFile);
        syncingReminderControls=false;
    }
    void SetReminderStatus(string text)
    {
        if(reminderStatus.Text==text)return;
        reminderStatus.Text=text;
        (UIElementAutomationPeer.FromElement(reminderStatus)??UIElementAutomationPeer.CreatePeerForElement(reminderStatus))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    bool SaveReminder(CalendarReminderSettings updated)
    {
        var safe=updated.Validated();
        try{if(live)reminderStore.Save(safe);reminderSettings=safe;RefreshReminderControls();ApplyReminderRuntime();return true;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){
            // If persistence fails, immediately honour opt-out for this run. Never leave live
            // playback/notifications enabled simply because the settings file isn't writable.
            reminderSettings=reminderSettings.ApplyUnsavedOptOut(safe);
            RefreshReminderControls();ApplyReminderRuntime();
            SetReminderStatus("تنظیم روی دیسک ذخیره نشد؛ غیرفعال‌سازی برای این اجرا اعمال شد، بعد از بازگشایی تنظیم ذخیره‌شده را بررسی کنید.");return false;
        }
    }
    void ApplyReminderRuntime()
    {
        if(!live||closed)return;
        alerts?.Update(reminderSettings,ReminderCity());
        if(reminderSettings.WidgetEnabled&&IsLoaded)
        {
            if(widget==null){
                var w=new PrayerWidgetWindow(reminderSettings,
                    ()=>{if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Show();Activate();},
                    ()=>SaveReminder(reminderSettings with {WidgetEnabled=false}),
                    pinned=>SaveReminder(reminderSettings with {WidgetPinned=pinned}),
                    (x,y)=>SaveReminder(reminderSettings with {WidgetX=x,WidgetY=y}));
                widget=w;
                w.Closed+=(_,_)=>{if(widget==w){widget=null;if(!closed&&reminderSettings.WidgetEnabled)SaveReminder(reminderSettings with {WidgetEnabled=false});}};
                try{w.Show();}catch(InvalidOperationException){if(widget==w)widget=null;SetReminderStatus("نمایش ابزارک ممکن نیست؛ دوباره امتحان کنید.");}
            }
            widget?.Update(DateTimeOffset.UtcNow,ReminderCity());
        }
        else if(widget!=null){var old=widget;widget=null;old.Close();}
    }
    void PickPrayerAudio()
    {
        var dialog=new OpenFileDialog{Title="انتخاب فایل مجاز اذان یا هشدار",Filter="فایل صوتی (*.wav;*.mp3;*.m4a;*.wma;*.aac)|*.wav;*.mp3;*.m4a;*.wma;*.aac",CheckFileExists=true,Multiselect=false};
        if(dialog.ShowDialog(this)!=true)return;
        if(!PrayerAudioPath.IsPlayable(dialog.FileName)){SetReminderStatus("فقط فایل محلی صوتیِ حداکثر ۱۰۰ مگابایت قابل انتخاب است.");return;}
        alerts?.Stop();if(SaveReminder(reminderSettings with {AudioFile=dialog.FileName,AudioEnabled=false}))SetReminderStatus("فایل انتخاب شد؛ پخش خودکار هنوز خاموش است.");
    }
    void Clear(){editing=null;list.SelectedItem=null;title.Clear();note.Clear();isNote.IsChecked=false;}
    void Write(List<CalendarEntry> updated)
    {
        if(!writable){MessageBox.Show("تقویم در حالت فقط‌خواندنی است.");return;}
        try{store.Save(updated);}catch(Exception){MessageBox.Show("ذخیره نشد؛ داده قبلی محفوظ است.");return;}
        entries=updated;status.Text="تغییر ذخیره شد.";
        try{windowsIntegration.ReconcileEntries();}catch(Exception){status.Text="رویداد ذخیره شد، اما بازخوانی یادآوری ویندوز ناموفق بود.";}
        Render();
    }
    void Save(){if(string.IsNullOrWhiteSpace(title.Text)){status.Text="عنوان را وارد کنید.";return;}var item=new CalendarEntry(editing??Guid.NewGuid(),selected,title.Text.Trim(),note.Text,isNote.IsChecked==true);Write(entries.Where(x=>x.Id!=item.Id).Append(item).ToList());}
    void Delete(){if(editing is not Guid id)return;if(MessageBox.Show("این مورد حذف شود؟","حذف",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Write(entries.Where(x=>x.Id!=id).ToList());}
    void Export()
    {
        if(HasDraft()){status.Text="ابتدا تغییرات را ذخیره کنید یا کنار بگذارید؛ فقط رویداد ذخیره‌شده قابل انتقال است.";return;}
        if(list.SelectedItem is not CalendarEntry item || item.IsNote){status.Text="ابتدا یک رویداد ذخیره‌شده را انتخاب کنید (یادداشت خصوصی منتقل نمی‌شود).";return;}
        var dialog=new SaveFileDialog{Title="فایل انتقال تودو (فقط عنوان و تاریخ)",Filter="بسته رویداد H Suite (*.hcalendar.json)|*.hcalendar.json",FileName="calendar-task.hcalendar.json",AddExtension=true,DefaultExt=".hcalendar.json"};
        if(!(exportDialog?.Invoke(dialog)??(dialog.ShowDialog(this)==true)))return;
        try{new CalendarTaskTransfer(1,item.Id,item.Day,item.Title).Write(dialog.FileName);status.Text="آماده است؛ در تودو «ورود رویداد تقویم» را بزنید. متن یادداشت منتقل نشده است.";}
        catch(Exception){status.Text="فایل انتقال ذخیره نشد.";}
    }
}
