using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace H.Calendar;

// Notifications respect documented shell eligibility, quiet time and the shell's
// actual balloon-shown callback. Never change OS volume, focus or mute settings.
internal sealed class PrayerShellNotification : IDisposable
{
    const uint CallbackMessage=0x8000+619, BalloonShow=0x0400+2,IconId=6196;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct IconData
    {
        public uint cbSize;public IntPtr hwnd;public uint id,flags,message;public IntPtr icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string tip;
        public uint state,stateMask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] public string info;
        public uint version;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] public string title;
        public uint infoFlags;public Guid guid;public IntPtr balloonIcon;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="Shell_NotifyIconW")]
    [return:MarshalAs(UnmanagedType.Bool)] static extern bool ShellNotify(uint action,ref IconData data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="LoadIconW")] static extern IntPtr LoadIcon(IntPtr instance,IntPtr name);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out uint state);
    readonly Window owner;bool installed;readonly IntPtr icon;
    HwndSource? source;
    Action? pending;
    long pendingAt;
    public PrayerShellNotification(Window owner){this.owner=owner;icon=LoadIcon(IntPtr.Zero,new IntPtr(32512));}
    public static bool Accepts()
    {
        try{return SHQueryUserNotificationState(out var state)==0&&state==5;/* QUNS_ACCEPTS_NOTIFICATIONS */}
        catch{return false;}
    }
    IconData Data()=>new(){cbSize=(uint)Marshal.SizeOf<IconData>(),hwnd=new WindowInteropHelper(owner).Handle,id=IconId,message=CallbackMessage,icon=icon,tip="H.Calendar • اذان",info="",title=""};
    bool Install()
    {
        var d=Data();if(d.hwnd==IntPtr.Zero||d.icon==IntPtr.Zero)return false;
        if(source==null){source=HwndSource.FromHwnd(d.hwnd);source?.AddHook(Hook);}
        d.flags=1|2|4;installed=ShellNotify(0,ref d);return installed;
    }
    IntPtr Hook(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        if(message==CallbackMessage&&wParam.ToInt64()==IconId&&lParam.ToInt64()==BalloonShow)
        {
            var callback=pending;pending=null;
            if(callback!=null&&Stopwatch.GetElapsedTime(pendingAt)<=TimeSpan.FromSeconds(30)&&Accepts())callback();
        }
        return IntPtr.Zero;
    }
    public bool Notify(string title,string message,Action? actuallyShown)
    {
        if(!Accepts())return false;
        try{
            if(!installed&&!Install())return false;
            pending=actuallyShown;pendingAt=Stopwatch.GetTimestamp();
            var d=Data();d.flags=0x10|0x40;d.infoFlags=0x1|0x10|0x80; // information, no sound, respect quiet time
            d.title=title.Length<=63?title:title[..63];d.info=message.Length<=255?message:message[..255];d.version=8000;
            if(ShellNotify(1,ref d))return true;
            // Explorer may have restarted: retry one missing registration, not a successful alert.
            installed=false;
            if(Install()&&ShellNotify(1,ref d))return true;
            pending=null;return false;
        }catch{pending=null;return false;}
    }
    public void ClearPending()=>pending=null;
    public void Dispose()
    {
        pending=null;
        if(installed)try{var d=Data();ShellNotify(2,ref d);}catch{}finally{installed=false;}
        if(source!=null){try{source.RemoveHook(Hook);}catch{}source=null;}
    }
}

internal sealed class CalendarPrayerAlerts : IDisposable
{
    readonly PrayerReminderEngine engine=new();
    readonly PrayerShellNotification shell;
    MediaPlayer? media;
    EventHandler<ExceptionEventArgs>? failed;
    EventHandler? ended;
    readonly DispatcherTimer stopTimer=new(){Interval=TimeSpan.FromSeconds(1)};
    readonly Action<string> show;
    long started;
    TimeSpan duration;
    CalendarReminderSettings? applied;
    CalendarPrayerTimes.City? selected;
    public CalendarPrayerAlerts(Window owner,Action<string> status)
    {
        shell=new(owner);show=status;
        stopTimer.Tick+=(_,_)=>{if(media!=null&&(!PrayerShellNotification.Accepts()||Stopwatch.GetElapsedTime(started)>=duration))Stop("پخش صدا پایان یافت یا ویندوز اعلان را محدود کرد.");};
    }
    public void Tick(DateTimeOffset utc,CalendarPrayerTimes.City city,CalendarReminderSettings settings)
    {
        var events=engine.Advance(utc,city,settings.AlertsEnabled,settings.PrayerMask);
        foreach(var prayer in events)
        {
            if(!PrayerShellNotification.Accepts()){
                show(prayer.Name+" • اعلان به‌دلیل وضعیت ویندوز پخش نشد.");continue;}
            // No audio simply because the shell accepted submission. Wait for the
            // matching real-time balloon display callback, which may never come in focus/quiet modes.
            Action? shown=settings.AudioEnabled&&settings.Volume>0?()=>{
                var current=applied;
                if(current==null||selected?.Name!=city.Name||!current.AlertsEnabled||!current.AudioEnabled||current.AudioFile!=settings.AudioFile||current.Volume<=0)return;
                if((current.PrayerMask&(prayer.Index==0?1:prayer.Index==2?2:4))==0)return;
                Play(current,TimeSpan.FromMinutes(3));
            }:null;
            var sent=shell.Notify(prayer.Name,prayer.City+" • "+CalendarPrayerTimes.Display(prayer.Instant)+" • محاسبهٔ تقریبی",shown);
            show(prayer.Name+" • "+(sent?"به ویندوز ارسال شد؛ صدا فقط پس از نمایش مجاز.":"اعلان سیستم در دسترس نیست."));
        }
    }
    public void Preview(CalendarReminderSettings settings)=>Play(settings,TimeSpan.FromSeconds(30));
    void Play(CalendarReminderSettings prefs,TimeSpan maximum)
    {
        Stop();
        if(!PrayerShellNotification.Accepts()){show("پخش صدا در وضعیت فعلی اعلان ویندوز مجاز نیست.");return;}
        if(prefs.Volume<=0){show("بلندی صدای برنامه روی صفر است.");return;}
        if(!PrayerAudioPath.IsPlayable(prefs.AudioFile)){show("فایل صوتی محلی و قابل پخش انتخاب کنید.");return;}
        try{
            var player=new MediaPlayer();media=player;
            failed=(_,_)=>{if(ReferenceEquals(media,player))Stop("فایل صوتی قابل پخش نیست؛ اعلان بدون صدا باقی می‌ماند.");};
            ended=(_,_)=>{if(ReferenceEquals(media,player))Stop("پخش پایان یافت.");};
            player.MediaFailed+=failed;player.MediaEnded+=ended;
            player.Open(new Uri(prefs.AudioFile,UriKind.Absolute));player.Volume=prefs.Volume;player.Play();
            if(ReferenceEquals(media,player)){started=Stopwatch.GetTimestamp();duration=maximum;stopTimer.Start();
            show("درخواست پخش صدای محلی ثبت شد. بلندی صدای ویندوز تغییر نکرد.");}
        }catch{Stop("پخش فایل صوتی ممکن نیست.");}
    }
    public void Update(CalendarReminderSettings prefs,CalendarPrayerTimes.City city)
    {
        bool changed=applied==null||selected?.Name!=city.Name||applied.AlertsEnabled!=prefs.AlertsEnabled||applied.PrayerMask!=prefs.PrayerMask;
        if(changed){engine.Reset(DateTimeOffset.UtcNow,city,prefs.AlertsEnabled,prefs.PrayerMask);shell.ClearPending();}
        if(media!=null&&(prefs.Volume==0||!prefs.AudioEnabled||!prefs.AlertsEnabled||applied?.AudioFile!=prefs.AudioFile))Stop();
        if(media!=null)media.Volume=prefs.Volume;
        if(!prefs.AlertsEnabled)shell.Dispose();
        if(!prefs.AudioEnabled||prefs.Volume==0||applied?.AudioFile!=prefs.AudioFile)shell.ClearPending();
        applied=prefs;selected=city;
    }
    public void ResetForClock(CalendarReminderSettings prefs,CalendarPrayerTimes.City city)
    {engine.Reset(DateTimeOffset.UtcNow,city,prefs.AlertsEnabled,prefs.PrayerMask);Stop();applied=prefs;selected=city;}
    public void Stop(string? reason=null)
    {
        shell.ClearPending();stopTimer.Stop();
        var old=media;media=null;
        if(old!=null)try{if(failed!=null)old.MediaFailed-=failed;if(ended!=null)old.MediaEnded-=ended;old.Stop();old.Close();}catch{}
        failed=null;ended=null;
        if(reason!=null)show(reason);
    }
    public void Dispose(){Stop();shell.Dispose();}
}
