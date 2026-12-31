using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
namespace H.Calendar;

public sealed class CalendarWindowsIntegration : IDisposable
{
    readonly Window owner;
    readonly Func<IReadOnlyList<CalendarEntry>> getEntries;
    readonly WindowsCalendarPreferenceStore preferences;
    readonly bool live;
    readonly Action clockChanged;
    readonly EventReminderRuntime runtime=new();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(10)};
    WindowsCalendarPreferences prefs;
    CalendarNativeTray? tray;
    bool disposed,timeSubscribed,powerSubscribed,updating;
    readonly Expander section=new(){Header="ویندوز و یادآوری رویدادها",IsExpanded=false,Margin=new Thickness(0,5,0,5)};
    readonly CheckBox trayCheck=new(){Content="نمایش تقویم کنار ساعت ویندوز"};
    readonly CheckBox remindersCheck=new(){Content="اعلان رویدادهای انتخاب‌شده"};
    readonly CheckBox titlesCheck=new(){Content="نمایش عنوان رویداد در اعلان (اختیاری)"};
    readonly ComboBox picker=new(){MinHeight=36,MaxDropDownHeight=260,DisplayMemberPath="Label",IsTextSearchEnabled=true};
    readonly TextBox time=new(){MaxLength=5,MinHeight=36,FlowDirection=FlowDirection.LeftToRight,TextAlignment=TextAlignment.Center};
    readonly TextBlock status=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
    readonly TextBlock localClock=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
    readonly TextBlock reminderInfo=new(){FontSize=12,TextWrapping=TextWrapping.Wrap};
    readonly Button save,remove,ics;
    public FrameworkElement Panel=>section;
    public bool IsActive=>runtime.Active;
    sealed record PickerRow(CalendarEntry Entry)
    {
        public string Label=>CalendarData.Persian(Entry.Day)+" • "+Entry.Title;
    }
    public CalendarWindowsIntegration(Window owner,CalendarStore store,Func<IReadOnlyList<CalendarEntry>> entries,bool reportStatus,Action clockChanged)
    {
        this.owner=owner;getEntries=entries;live=reportStatus;this.clockChanged=clockChanged;
        preferences=new(Path.Combine(Path.GetDirectoryName(store.OccasionsFolder)!,"windows-integration.json"));
        prefs=reportStatus?preferences.Load():new();
        section.SetResourceReference(Control.ForegroundProperty,"CalendarInk");AutomationProperties.SetName(section,"یکپارچگی ویندوز و یادآوری رویدادها");
        var group=new StackPanel{Margin=new Thickness(3,6,3,4)};section.Content=group;
        foreach(var t in new[]{status,localClock,reminderInfo})t.SetResourceReference(FrameworkElement.StyleProperty,"CalendarSecondary");
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);
        foreach(var check in new[]{trayCheck,remindersCheck,titlesCheck}){check.SetResourceReference(Control.ForegroundProperty,"CalendarInk");check.Margin=new Thickness(2,5,2,5);group.Children.Add(check);}
        group.Children.Add(Label("نماد کنار ساعت فقط با انتخاب شما یا هنگام فعال بودن اعلان‌ها ظاهر می‌شود. بستن تقویم باعث خروج واقعی است.",11));
        group.Children.Add(localClock);group.Children.Add(Label("رویداد ذخیره‌شده",13,true));
        picker.SetResourceReference(Control.BackgroundProperty,SystemColors.WindowBrushKey);
        picker.SetResourceReference(Control.ForegroundProperty,SystemColors.WindowTextBrushKey);
        AutomationProperties.SetName(picker,"رویداد ذخیره‌شده برای یادآوری");
        VirtualizingStackPanel.SetIsVirtualizing(picker,true);ScrollViewer.SetCanContentScroll(picker,true);
        group.Children.Add(picker);
        group.Children.Add(Label("ساعت یادآوری در ساعت محلی ویندوز (HH:mm)",12));
        time.SetResourceReference(FrameworkElement.StyleProperty,"CalendarInput");AutomationProperties.SetName(time,"ساعت یادآوری رویداد");
        group.Children.Add(time);group.Children.Add(reminderInfo);
        var actions=new WrapPanel();save=Btn("ثبت زمان یادآوری",SaveSelected);remove=Btn("حذف یادآوری",RemoveSelected);ics=Btn("خروجی ICS رویداد",ExportSelected);
        actions.Children.Add(save);actions.Children.Add(remove);actions.Children.Add(ics);group.Children.Add(actions);
        group.Children.Add(Label("اعلان فقط برای رویداد ذخیره‌شده و در زمان انتخابی است، نه یادداشت. پس از خواب طولانی یا تغییر ساعت، اعلان قدیمی تکرار نمی‌شود. ICS فقط با انتخاب مسیر، عنوان و تاریخ همین رویداد را صادر می‌کند.",11));
        group.Children.Add(status);
        trayCheck.Click+=(_,_)=>Change(prefs with {TrayEnabled=trayCheck.IsChecked==true});
        remindersCheck.Click+=(_,_)=>Change(prefs with {RemindersEnabled=remindersCheck.IsChecked==true});
        titlesCheck.Click+=(_,_)=>Change(prefs with {ShowTitles=titlesCheck.IsChecked==true});
        picker.SelectionChanged+=(_,_)=>{if(!updating)RefreshSelection();};
        timer.Tick+=(_,_)=>Tick(DateTimeOffset.UtcNow);
        if(live){owner.Loaded+=OnLoaded;owner.Closed+=OnClosed;}
        else owner.Closed+=OnClosed;
        RefreshEntries();RefreshToggles();UpdateClock();
    }
    void OnLoaded(object sender,RoutedEventArgs e)
    {
        if(disposed||runtime.Active)return;
        runtime.Start(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);
        try{SystemEvents.TimeChanged+=OnTimeChanged;timeSubscribed=true;SystemEvents.PowerModeChanged+=OnPowerChanged;powerSubscribed=true;}
        catch{if(timeSubscribed)SystemEvents.TimeChanged-=OnTimeChanged;if(powerSubscribed)SystemEvents.PowerModeChanged-=OnPowerChanged;timeSubscribed=powerSubscribed=false;}
        ApplyTray();timer.Start();SetStatus("یکپارچگی محلی آماده است؛ هیچ حساب یا سرویس راه‌اندازی خودکار تغییر نکرد.");
    }
    void OnClosed(object? sender,EventArgs e)=>Dispose();
    void OnTimeChanged(object? sender,EventArgs e)=>QueueClockReset();
    void OnPowerChanged(object? sender,PowerModeChangedEventArgs e){if(e.Mode is PowerModes.Resume or PowerModes.Suspend)QueueClockReset();}
    void QueueClockReset()
    {
        if(disposed||owner.Dispatcher.HasShutdownStarted)return;
        try{owner.Dispatcher.BeginInvoke(new Action(()=>{
            if(disposed)return;
            TimeZoneInfo.ClearCachedData();runtime.ResetClock(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);
            clockChanged();UpdateClock();RefreshEntries();SetStatus("ساعت و منطقه زمانی ویندوز بازخوانی شد؛ اعلان گذشته تکرار نمی‌شود.");
        }));}catch(InvalidOperationException){}
    }
    void UpdateClock()
    {
        var local=DateTimeOffset.Now;var zone=TimeZoneInfo.Local;
        localClock.Text="ساعت ویندوز: "+CalendarData.Fa(local.ToString("HH:mm",CultureInfo.InvariantCulture))+" • "+zone.Id+" (UTC"+local.ToString("zzz",CultureInfo.InvariantCulture)+")";
        tray?.SetDate(local.LocalDateTime.Date);
    }
    void Tick(DateTimeOffset utc)
    {
        if(disposed||!runtime.Active)return;
        UpdateClock();
        foreach(var occurrence in runtime.Tick(utc,TimeZoneInfo.Local,getEntries(),prefs)){
            var (result,updated)=EventReminderRuntime.Deliver(occurrence,prefs,TrySave,occ=>tray?.Notify(occ,prefs.ShowTitles)==true);
            prefs=updated;
            SetStatus(result switch {
                EventDeliveryStatus.Submitted=>"یادآوری رویداد «"+occurrence.Entry.Title+"» به ویندوز ارسال شد.",
                EventDeliveryStatus.Suppressed=>"یادآوری رویداد ثبت شد؛ وضعیت اعلان ویندوز اجازهٔ نمایش نداد.",
                EventDeliveryStatus.SaveFailed=>"ثبت وضعیت یادآوری ممکن نیست؛ برای پیشگیری از تکرار، اعلان ارسال نشد.",
                _=>"یادآوری قبلاً ثبت شده است."});
        }
    }
    bool TrySave(WindowsCalendarPreferences next)
    {
        try{if(live)preferences.Save(next);return true;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
    }
    void Change(WindowsCalendarPreferences next)
    {
        var validated=next.Validated();
        if(TrySave(validated)){prefs=validated;SetStatus("تنظیم یادآوری ذخیره شد.");}
        else{prefs=prefs.ApplyUnsavedOptOut(validated);SetStatus("تنظیم ذخیره نشد؛ غیرفعال‌سازی در این اجرا اعمال شد.");}
        runtime.ResetClock(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);
        RefreshToggles();RefreshSelection();ApplyTray();
    }
    void RefreshToggles(){trayCheck.IsChecked=prefs.TrayEnabled;remindersCheck.IsChecked=prefs.RemindersEnabled;titlesCheck.IsChecked=prefs.ShowTitles;}
    void ApplyTray()
    {
        if(!live||disposed||!runtime.Active)return;
        if(!prefs.TrayEnabled&&!prefs.RemindersEnabled)
        {
            if(tray!=null&&!owner.IsVisible)Restore();
            tray?.Dispose();tray=null;return;
        }
        if(tray==null)
            try{tray=new CalendarNativeTray(Restore,OpenSection,()=>{if(!disposed)owner.Hide();},()=>{if(!disposed)owner.Close();});}
            catch(Exception){SetStatus("نماد یا اعلان ویندوز در دسترس نیست.");return;}
        tray.SetDate(DateTime.Today);
    }
    void Restore()
    {
        if(disposed)return;
        if(!owner.IsVisible)owner.Show();
        if(owner.WindowState==WindowState.Minimized)owner.WindowState=WindowState.Normal;
        owner.Activate();
    }
    void OpenSection(){Restore();section.IsExpanded=true;section.BringIntoView();}
    public void RefreshEntries()
    {
        var selected=(picker.SelectedItem as PickerRow)?.Entry.Id;
        var items=getEntries().Where(x=>!x.IsNote).OrderBy(x=>x.Day<DateTime.Today).ThenBy(x=>x.Day).ThenBy(x=>x.Title).Select(x=>new PickerRow(x)).ToList();
        if(picker.ItemsSource is List<PickerRow> old&&old.SequenceEqual(items))return;
        updating=true;picker.ItemsSource=items;picker.SelectedItem=items.FirstOrDefault(x=>x.Entry.Id==selected)??items.FirstOrDefault();updating=false;
        runtime.ResetClock(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);RefreshSelection();
    }
    CalendarEntry? Chosen=>(picker.SelectedItem as PickerRow)?.Entry;
    void RefreshSelection()
    {
        var selected=Chosen;save.IsEnabled=ics.IsEnabled=selected!=null;
        var pref=selected==null?null:prefs.Reminders.FirstOrDefault(x=>x.EventId==selected.Id);
        remove.IsEnabled=pref!=null;time.Text=pref==null?"۰۹:۰۰":EventReminderTime.Display(pref.Minute);
        var ids=getEntries().Where(e=>!e.IsNote).Select(e=>e.Id).ToHashSet();int count=prefs.Reminders.Count(x=>ids.Contains(x.EventId));
        reminderInfo.Text=(pref==null?"برای این رویداد یادآوری ثبت نشده.":"زمان ثبت‌شده: "+EventReminderTime.Display(pref.Minute))+" • "+CalendarData.Fa(count)+" یادآوری ثبت‌شده"+(!prefs.RemindersEnabled?" • اعلان کلی خاموش است":"");
    }
    void SaveSelected()
    {
        if(Chosen is not CalendarEntry e||!EventReminderTime.TryMinute(time.Text,out int minute)){SetStatus("رویداد و ساعت معتبر مانند ۰۹:۳۰ را انتخاب کنید.");return;}
        var resolved=EventReminderTime.Resolve(e.Day,minute,TimeZoneInfo.Local);
        if(resolved==null){SetStatus("این ساعت در تغییر ساعت فصلی معتبر نیست؛ ساعت دیگری انتخاب کنید.");return;}
        if(live&&resolved.Value<=DateTimeOffset.UtcNow){SetStatus("زمان انتخاب‌شده گذشته است؛ ساعت آینده را انتخاب کنید.");return;}
        if(!prefs.Reminders.Any(x=>x.EventId==e.Id)&&prefs.Reminders.Count>=512){SetStatus("سقف ۵۱۲ یادآوری است؛ یک مورد قبلی را حذف کنید.");return;}
        Change(prefs with {Reminders=prefs.Reminders.Where(x=>x.EventId!=e.Id).Append(new EventReminderPreference(e.Id,minute)).ToList()});
    }
    void RemoveSelected(){if(Chosen is { } e)Change(prefs with {Reminders=prefs.Reminders.Where(x=>x.EventId!=e.Id).ToList()});}
    void ExportSelected()
    {
        if(Chosen is not CalendarEntry e)return;
        var dialog=new SaveFileDialog{Title="خروجی تقویم ICS (فقط عنوان و تاریخ رویداد)",Filter="iCalendar (*.ics)|*.ics",FileName="hsuite-event.ics",AddExtension=true,DefaultExt=".ics",OverwritePrompt=true};
        if(dialog.ShowDialog(owner)!=true)return;
        try{File.WriteAllText(dialog.FileName,CalendarIcs.Export(e,DateTimeOffset.UtcNow),new UTF8Encoding(false));SetStatus("فایل ICS ذخیره شد؛ یادداشت و حساب شخصی منتقل نشد.");}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){SetStatus("ذخیرهٔ فایل تقویم ممکن نیست.");}
    }
    void SetStatus(string message)
    {
        if(status.Text==message)return;status.Text=message;
        (UIElementAutomationPeer.FromElement(status)??UIElementAutomationPeer.CreatePeerForElement(status))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;runtime.Shutdown();timer.Stop();
        owner.Loaded-=OnLoaded;owner.Closed-=OnClosed;
        try{if(timeSubscribed)SystemEvents.TimeChanged-=OnTimeChanged;}catch{}
        try{if(powerSubscribed)SystemEvents.PowerModeChanged-=OnPowerChanged;}catch{}
        try{tray?.Dispose();}catch{}tray=null;
    }
    static TextBlock Label(string text,int size,bool strong=false)
    {
        var t=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(1,4,1,4)};
        t.SetResourceReference(FrameworkElement.StyleProperty,strong?"CalendarText":"CalendarSecondary");if(strong)t.FontWeight=FontWeights.SemiBold;return t;
    }
    static Button Btn(string text,Action onClick)
    {
        var b=new Button{Content=text};b.SetResourceReference(FrameworkElement.StyleProperty,"CalendarButton");AutomationProperties.SetName(b,text);b.Click+=(_,_)=>onClick();return b;
    }
}
internal sealed class CalendarNativeTray : IDisposable
{
    readonly Forms.NotifyIcon icon;
    readonly Forms.ContextMenuStrip menu;
    readonly Drawing.Icon? ownedIcon;
    bool disposed;
    public CalendarNativeTray(Action restore,Action reminders,Action hide,Action exit)
    {
        menu=new(){RightToLeft=Forms.RightToLeft.Yes};
        try{using var stream=Application.GetResourceStream(new Uri("pack://application:,,,/H.Calendar;component/calendar.ico"))?.Stream;
            if(stream!=null){using var original=new Drawing.Icon(stream);ownedIcon=(Drawing.Icon)original.Clone();}}
        catch(Exception e) when(e is IOException or ArgumentException or InvalidOperationException){}
        icon=new Forms.NotifyIcon{Icon=ownedIcon??Drawing.SystemIcons.Application,Text="H.Calendar • تقویم",ContextMenuStrip=menu};
        menu.Items.Add("نمایش تقویم",null,(_,_)=>restore());
        menu.Items.Add("یادآوری رویدادها",null,(_,_)=>reminders());
        menu.Items.Add("پنهان‌کردن پنجره",null,(_,_)=>hide());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("خروج کامل از تقویم",null,(_,_)=>exit());
        icon.DoubleClick+=(_,_)=>restore();icon.BalloonTipClicked+=(_,_)=>reminders();icon.Visible=true;
    }
    public void SetDate(DateTime day)
    {
        if(disposed)return;string text="H.Calendar • "+CalendarData.Persian(day);if(icon.Text!=text)icon.Text=text.Length<=63?text:text[..63];
    }
    public bool Notify(EventReminderOccurrence occurrence,bool showTitle)
    {
        if(disposed||!PrayerShellNotification.Accepts())return false;
        try{
            string description=(showTitle?occurrence.Entry.Title+" • ":"")+"زمان یادآوری رویداد "+EventReminderTime.Display(occurrence.Minute);
            icon.ShowBalloonTip(6000,"یادآوری تقویم",description,Forms.ToolTipIcon.Info);return true;
        }catch(Exception){return false;}
    }
    public void Dispose(){if(disposed)return;disposed=true;try{icon.Visible=false;}catch{}try{icon.Dispose();}finally{menu.Dispose();ownedIcon?.Dispose();}}
}
