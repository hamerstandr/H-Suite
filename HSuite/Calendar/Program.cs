using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using H.Core;
namespace H.Calendar;
public static class Program
{
    [STAThread] public static void Main(string[] args)
    {
        using var mutex=new System.Threading.Mutex(true, "Local\\HSuite.Calendar."+System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value,out var first);
        if(!first)return;
        var app=new Application();
        H.UI.Glass.Install(true);
        var store=new CalendarStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","Calendar","events.json"));
        app.Run(new CalendarWindow(store));
    }
}
public sealed class CalendarWindow : Window
{
    readonly CalendarStore store;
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
    readonly ListBox list=new(){MaxHeight=154,MinHeight=62};
    readonly TextBox title=new(){MaxLength=160,MinHeight=36};
    readonly TextBox note=new(){AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MaxLength=4000,MinHeight=65,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly CheckBox isNote=new(){Content="یادداشت (به‌جای رویداد)"};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    readonly CheckBox national=new(){Content="ملی",IsChecked=true},religious=new(){Content="مذهبی",IsChecked=true};
    Guid? editing;
    static SolidColorBrush Brush(string s)=>new((Color)ColorConverter.ConvertFromString(s));
    static TextBlock Label(string text,int size=14)=>new(){Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,4)};
    static Button Btn(string text,Action action)
    {
        var b=new Button{Content=text,MinHeight=39,Padding=new Thickness(10,5,10,5),Margin=new Thickness(3),Background=Brush("#E0F5F5"),Foreground=Brush("#12343F"),BorderBrush=Brush("#78AAA9"),FontSize=14};
        b.Click+=(_,_)=>action();AutomationProperties.SetName(b,text);return b;
    }
    static Border Card(UIElement child)=>new(){CornerRadius=new CornerRadius(16),BorderThickness=new Thickness(1),BorderBrush=Brush("#7EA5B4"),Background=Brush("#25394C"),Padding=new Thickness(14),Margin=new Thickness(4),Child=child};
    public CalendarWindow(CalendarStore store,bool reportStatus=true)
    {
        this.store=store;remoteCache=new OccasionCache(store.OccasionsFolder);Title="H.Calendar • تقویم و برنامه‌ریزی";
        Width=940;Height=760;MinWidth=440;MinHeight=510;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FlowDirection=FlowDirection.RightToLeft;Language=System.Windows.Markup.XmlLanguage.GetLanguage("fa-IR");FontFamily=new FontFamily("Segoe UI, Tahoma");
        Icon=new BitmapImage(new Uri("pack://application:,,,/H.Calendar;component/calendar.ico"));Foreground=Brushes.White;UseLayoutRounding=true;
        (year,month,_)=CalendarData.Parts(now);
        try{entries=store.Load();}catch(Exception){writable=false;status.Text="فایل تقویم قابل خواندن نیست؛ برای حفظ داده‌ها امکان تغییر موقتاً غیرفعال شد.";}
        var panel=new StackPanel{Margin=new Thickness(12)};
        panel.Children.Add(Label("تقویم شمسی  •  H.Calendar",24));
        panel.Children.Add(Label("برنامه‌ریزی آفلاین، مناسبت‌ها و یادداشت‌های شخصی"));
        var nav=new DockPanel();var prev=Btn("ماه قبل",()=>Move(-1));var next=Btn("ماه بعد",()=>Move(1));
        DockPanel.SetDock(prev,Dock.Right);DockPanel.SetDock(next,Dock.Left);nav.Children.Add(prev);nav.Children.Add(next);nav.Children.Add(header);
        var filters=new WrapPanel();filters.Children.Add(Btn("امروز",()=>{selected=now=DateTime.Today;(year,month,_)=CalendarData.Parts(now);Render();}));
        filters.Children.Add(national);filters.Children.Add(religious);national.Click+=(_,_)=>Render();religious.Click+=(_,_)=>Render();
        var calendar=new StackPanel();calendar.Children.Add(nav);calendar.Children.Add(filters);
        var weekdays=new UniformGrid{Columns=7};
        foreach(var day in new[]{"ش","ی","د","س","چ","پ","ج"})weekdays.Children.Add(new TextBlock{Text=day,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center,Margin=new Thickness(3)});
        calendar.Children.Add(weekdays);calendar.Children.Add(cards);calendar.Children.Add(provenance);
        var syncRow=new WrapPanel();refreshButton=Btn("به‌روزرسانی مناسبت‌ها",()=>_ = RefreshOccasions(true));syncRow.Children.Add(refreshButton);autoRefresh.IsChecked=remoteCache.AutoEnabled;syncRow.Children.Add(autoRefresh);calendar.Children.Add(syncRow);calendar.Children.Add(syncStatus);panel.Children.Add(Card(calendar));
        autoRefresh.Click+=(_,_)=>{try{remoteCache.AutoEnabled=autoRefresh.IsChecked==true;if(remoteCache.AutoEnabled)_=RefreshOccasions(false);}catch(Exception){autoRefresh.IsChecked=remoteCache.AutoEnabled;syncStatus.Text="ذخیره تنظیم به‌روزرسانی ممکن نیست.";}};
        var editor=new StackPanel();editor.Children.Add(details);editor.Children.Add(occasions);
        editor.Children.Add(Label("رویدادها و یادداشت‌های این روز"));editor.Children.Add(list);list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is CalendarEntry item){editing=item.Id;title.Text=item.Title;note.Text=item.Note;isNote.IsChecked=item.IsNote;}};
        editor.Children.Add(Label("عنوان"));editor.Children.Add(title);editor.Children.Add(Label("توضیحات / یادداشت"));editor.Children.Add(note);editor.Children.Add(isNote);
        var actions=new WrapPanel();actions.Children.Add(Btn("جدید",Clear));actions.Children.Add(Btn("ذخیره",Save));actions.Children.Add(Btn("حذف",Delete));actions.Children.Add(Btn("افزودن به تودو",Export));
        editor.Children.Add(actions);editor.Children.Add(status);panel.Children.Add(Card(editor));
        Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        H.UI.Glass.Attach(this,true);
        if(reportStatus){var pub=new CompanionStatus.Publisher("calendar",()=>entries.Count(x=>x.Day==DateTime.Today));Closed+=(_,_)=>pub.Dispose();}
        Render();
        if(reportStatus){Loaded+=(_,_)=>{refreshTimer.Start();_=RefreshOccasions(false);};refreshTimer.Tick+=(_,_)=>_ = RefreshOccasions(false);}
        Closed+=(_,_)=>{closed=true;refreshTimer.Stop();fetchCancellation.Cancel();};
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
    void Move(int direction){var d=CalendarData.Date(year,month,1).AddDays(direction<0?-1:CalendarData.Days(year,month));var p=CalendarData.Parts(d);if(p.Year<1300||p.Year>1578)return;year=p.Year;month=p.Month;selected=CalendarData.Date(year,month,1);Render();}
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
            var text=CalendarData.Fa(d)+(cnt>0?" •":"")+(ev.Count>0?" ◆":"");
            var b=Btn(text,()=>{selected=date;Render();});b.MinWidth=37;b.Padding=new Thickness(2);b.Margin=new Thickness(2);
            b.Background=date==selected?Brush("#0B7184"):date==now?Brush("#D8F2D0"):holiday?Brush("#F9DFDF"):Brush("#E2EDF2");
            b.Foreground=date==selected?Brushes.White:holiday?Brush("#8B2535"):Brush("#12343F");
            var tooltip=CalendarData.Persian(date)+(ev.Count>0?" • "+string.Join("، ",ev.Select(x=>x.Title)):"");
            b.ToolTip=tooltip;AutomationProperties.SetName(b,tooltip);cards.Children.Add(b);
        }
        RenderDetails(preserveEditor);
    }
    void RenderDetails(bool preserveEditor=false)
    {
        details.Text=CalendarData.Persian(selected)+" | "+selected.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        var p=CalendarData.Parts(selected);occasions.Children.Clear();
        foreach(var x in VisibleEvents(p.Year,p.Month,p.Day))occasions.Children.Add(Label((x.Holiday?"تعطیل • ":"مناسبت • ")+x.Title));
        if(!preserveEditor){list.ItemsSource=entries.Where(x=>x.Day==selected).OrderBy(x=>x.Title).ToList();Clear();}
    }
    void Clear(){editing=null;list.SelectedItem=null;title.Clear();note.Clear();isNote.IsChecked=false;}
    void Write(List<CalendarEntry> updated){if(!writable){MessageBox.Show("تقویم در حالت فقط‌خواندنی است.");return;}try{store.Save(updated);entries=updated;status.Text="تغییر ذخیره شد.";Render();}catch(Exception){MessageBox.Show("ذخیره نشد؛ داده قبلی محفوظ است.");}}
    void Save(){if(string.IsNullOrWhiteSpace(title.Text)){status.Text="عنوان را وارد کنید.";return;}var item=new CalendarEntry(editing??Guid.NewGuid(),selected,title.Text.Trim(),note.Text,isNote.IsChecked==true);Write(entries.Where(x=>x.Id!=item.Id).Append(item).ToList());}
    void Delete(){if(editing is not Guid id)return;if(MessageBox.Show("این مورد حذف شود؟","حذف",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Write(entries.Where(x=>x.Id!=id).ToList());}
    void Export()
    {
        if(list.SelectedItem is not CalendarEntry item || item.IsNote){status.Text="ابتدا یک رویداد ذخیره‌شده را انتخاب کنید (یادداشت خصوصی منتقل نمی‌شود).";return;}
        var dialog=new SaveFileDialog{Title="فایل انتقال تودو (فقط عنوان و تاریخ)",Filter="بسته رویداد H Suite (*.hcalendar.json)|*.hcalendar.json",FileName="calendar-task.hcalendar.json",AddExtension=true,DefaultExt=".hcalendar.json"};
        if(dialog.ShowDialog(this)!=true)return;
        try{new CalendarTaskTransfer(1,item.Id,item.Day,item.Title).Write(dialog.FileName);status.Text="آماده است؛ در تودو «ورود رویداد تقویم» را بزنید. متن یادداشت منتقل نشده است.";}
        catch(Exception){status.Text="فایل انتقال ذخیره نشد.";}
    }
}
