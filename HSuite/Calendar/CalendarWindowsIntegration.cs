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
    ICalendarTrayAdapter? tray;
    readonly Func<Action,Action,Action,Action,ICalendarTrayAdapter> trayFactory;
    readonly bool subscribeSystemEvents;
    DateTimeOffset lastTrayAttempt=DateTimeOffset.MinValue;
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
    public CalendarWindowsIntegration(Window owner,CalendarStore store,Func<IReadOnlyList<CalendarEntry>> entries,bool reportStatus,Action clockChanged,
        Func<Action,Action,Action,Action,ICalendarTrayAdapter>? trayFactory=null,bool subscribeSystemEvents=true)
    {
        this.owner=owner;getEntries=entries;live=reportStatus;this.clockChanged=clockChanged;
        this.trayFactory=trayFactory??((restore,reminders,hide,exit)=>new CalendarNativeTray(restore,reminders,hide,exit));this.subscribeSystemEvents=subscribeSystemEvents;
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
        if(subscribeSystemEvents)try{SystemEvents.TimeChanged+=OnTimeChanged;timeSubscribed=true;SystemEvents.PowerModeChanged+=OnPowerChanged;powerSubscribed=true;}
        catch{if(timeSubscribed)SystemEvents.TimeChanged-=OnTimeChanged;if(powerSubscribed)SystemEvents.PowerModeChanged-=OnPowerChanged;timeSubscribed=powerSubscribed=false;}
        bool trayReady=ApplyTray();timer.Start();if(trayReady)SetStatus("یکپارچگی محلی آماده است؛ هیچ حساب یا سرویس راه‌اندازی خودکار تغییر نکرد.");
    }
    void OnClosed(object? sender,EventArgs e)=>Dispose();
    void OnTimeChanged(object? sender,EventArgs e)=>QueueClockReset();
    void OnPowerChanged(object? sender,PowerModeChangedEventArgs e){if(e.Mode is PowerModes.Resume or PowerModes.Suspend)QueueClockReset();}
    void QueueClockReset()
    {
        if(disposed||owner.Dispatcher.HasShutdownStarted)return;
        try{owner.Dispatcher.BeginInvoke(new Action(()=>{
            if(disposed)return;
            TimeZoneInfo.ClearCachedData();lastTrayAttempt=DateTimeOffset.MinValue;runtime.ResetClock(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);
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
        if((prefs.TrayEnabled||prefs.RemindersEnabled)&&tray==null&&DateTimeOffset.UtcNow-lastTrayAttempt>=TimeSpan.FromSeconds(30))ApplyTray();
        if(prefs.RemindersEnabled&&tray==null)return; // wait only the bounded due window; no false delivery ledger
        foreach(var occurrence in runtime.Tick(utc,TimeZoneInfo.Local,getEntries(),prefs)){
            var (result,updated)=EventReminderRuntime.DeliverAtomic(occurrence,prefs,preferences.RecordDelivery,(occ,recorded)=>tray?.Notify(occ,recorded.ShowTitles)==true);
            var previous=prefs;prefs=updated;
            if(previous.TrayEnabled!=prefs.TrayEnabled||previous.RemindersEnabled!=prefs.RemindersEnabled||previous.ShowTitles!=prefs.ShowTitles||!previous.Reminders.SequenceEqual(prefs.Reminders)){
                string draft=time.Text;RefreshToggles();RefreshSelection();time.Text=draft;ApplyTray();}
            SetStatus(result switch {
                EventDeliveryStatus.Submitted=>prefs.ShowTitles?"یادآوری رویداد «"+occurrence.Entry.Title+"» به ویندوز ارسال شد.":"یادآوری رویداد به ویندوز ارسال شد.",
                EventDeliveryStatus.Suppressed=>"یادآوری رویداد ثبت شد؛ وضعیت اعلان ویندوز اجازهٔ نمایش نداد.",
                EventDeliveryStatus.SaveFailed=>"ثبت وضعیت یادآوری ممکن نیست؛ برای پیشگیری از تکرار، اعلان ارسال نشد.",
                _=>"یادآوری قبلاً ثبت شده است."});
        }
    }
    void Change(WindowsCalendarPreferences next,bool preserveDraft=true)
    {
        var old=prefs;var validated=next.Validated();string draft=time.Text;
        try{prefs=live?preferences.Save(validated):validated;SetStatus("تنظیم یادآوری ذخیره شد.");}
        catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException){prefs=prefs.ApplyUnsavedOptOut(validated);SetStatus("تنظیم ذخیره نشد؛ غیرفعال‌سازی در این اجرا اعمال شد.");}
        if(old.RemindersEnabled!=prefs.RemindersEnabled||!old.Reminders.SequenceEqual(prefs.Reminders))runtime.ResetClock(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);
        RefreshToggles();RefreshSelection();if(preserveDraft)time.Text=draft;ApplyTray();
    }
    void RefreshToggles(){trayCheck.IsChecked=prefs.TrayEnabled;remindersCheck.IsChecked=prefs.RemindersEnabled;titlesCheck.IsChecked=prefs.ShowTitles;}
    bool ApplyTray()
    {
        if(!live||disposed||!runtime.Active)return true;
        if(!prefs.TrayEnabled&&!prefs.RemindersEnabled)
        {
            if(tray!=null&&!owner.IsVisible)Restore();
            tray?.Dispose();tray=null;return true;
        }
        if(tray==null)
        {
            lastTrayAttempt=DateTimeOffset.UtcNow;
            try{tray=trayFactory(Restore,OpenSection,()=>{if(!disposed)owner.Hide();},()=>{if(!disposed)owner.Close();});}
            catch(Exception){SetStatus("نماد یا اعلان ویندوز در دسترس نیست؛ هیچ یادآوری به‌عنوان ارسال‌شده ثبت نمی‌شود.");return false;}
        }
        tray.SetDate(DateTime.Today);return true;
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
        var selected=(picker.SelectedItem as PickerRow)?.Entry.Id;string draft=time.Text;
        var items=getEntries().Where(x=>!x.IsNote).OrderBy(x=>x.Day<DateTime.Today).ThenBy(x=>x.Day).ThenBy(x=>x.Title).Select(x=>new PickerRow(x)).ToList();
        if(picker.ItemsSource is List<PickerRow> old&&old.SequenceEqual(items))return;
        var prior=(picker.ItemsSource as List<PickerRow>)??[];
        var scheduled=prefs.Reminders.Select(x=>x.EventId).ToHashSet();
        var oldDates=prior.Where(r=>scheduled.Contains(r.Entry.Id)).Select(r=>(r.Entry.Id,r.Entry.Day)).OrderBy(x=>x.Id).ToArray();
        var newDates=items.Where(r=>scheduled.Contains(r.Entry.Id)).Select(r=>(r.Entry.Id,r.Entry.Day)).OrderBy(x=>x.Id).ToArray();
        updating=true;picker.ItemsSource=items;picker.SelectedItem=items.FirstOrDefault(x=>x.Entry.Id==selected)??items.FirstOrDefault();updating=false;
        if(!oldDates.SequenceEqual(newDates))runtime.ResetClock(DateTimeOffset.UtcNow,TimeZoneInfo.Local,prefs);
        RefreshSelection();if(selected!=null&&Chosen?.Id==selected)time.Text=draft;
    }
    // Called only after the application's event store confirms a successful edit/delete.
    // Never prune because an unreadable event file returned an empty list on startup.
    public void ReconcileEntries()
    {
        var ids=getEntries().Where(x=>!x.IsNote).Select(x=>x.Id).ToHashSet();
        var retained=prefs.Reminders.Where(x=>ids.Contains(x.EventId)).ToList();
        if(retained.Count!=prefs.Reminders.Count)Change(prefs with {Reminders=retained});
        RefreshEntries();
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
        Change(prefs with {Reminders=prefs.Reminders.Where(x=>x.EventId!=e.Id).Append(new EventReminderPreference(e.Id,minute)).ToList()},false);
    }
    void RemoveSelected(){if(Chosen is { } e)Change(prefs with {Reminders=prefs.Reminders.Where(x=>x.EventId!=e.Id).ToList()},false);}
    void ExportSelected()
    {
        if(Chosen is not CalendarEntry e)return;
        var dialog=new SaveFileDialog{Title="خروجی تقویم ICS (فقط عنوان و تاریخ رویداد)",Filter="iCalendar (*.ics)|*.ics",FileName="hsuite-event.ics",AddExtension=true,DefaultExt=".ics",OverwritePrompt=true};
        if(dialog.ShowDialog(owner)!=true)return;
        try{File.WriteAllText(dialog.FileName,CalendarIcs.Export(e,DateTimeOffset.UtcNow),new UTF8Encoding(false));SetStatus("فایل ICS ذخیره شد؛ یادداشت و حساب شخصی منتقل نشد.");}
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException){SetStatus("ذخیرهٔ فایل تقویم ممکن نیست.");}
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
public interface ICalendarTrayAdapter : IDisposable
{
    void SetDate(DateTime day);
    bool Notify(EventReminderOccurrence occurrence,bool showTitle);
}
internal sealed class CalendarNativeTray : ICalendarTrayAdapter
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
