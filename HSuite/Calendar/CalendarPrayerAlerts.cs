using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace H.Calendar;

// Notification eligibility is checked with the documented shell API. Neither the
// notification nor MediaPlayer modifies Windows volume, focus or mute settings.
internal sealed class PrayerShellNotification : IDisposable
{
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
    public PrayerShellNotification(Window owner){this.owner=owner;icon=LoadIcon(IntPtr.Zero,new IntPtr(32512));}
    public static bool Accepts()
    {
        try{return SHQueryUserNotificationState(out var state)==0&&state==5;/* QUNS_ACCEPTS_NOTIFICATIONS */}
        catch{return false;}
    }
    IconData Data()=>new(){cbSize=(uint)Marshal.SizeOf<IconData>(),hwnd=new WindowInteropHelper(owner).Handle,id=6196,icon=icon,tip="H.Calendar • اذان",info="",title=""};
    public bool Notify(string title,string message)
    {
        if(!Accepts())return false;
        try{
            var d=Data();if(d.hwnd==IntPtr.Zero||d.icon==IntPtr.Zero)return false;
            if(!installed){d.flags=2|4;installed=ShellNotify(0,ref d);if(!installed)return false;}
            d=Data();d.flags=0x10|0x40;d.infoFlags=0x1|0x10|0x80; // information, no sound, respect quiet time
            d.title=title.Length<=63?title:title[..63];d.info=message.Length<=255?message:message[..255];d.version=8000;
            if(ShellNotify(1,ref d))return true; // shell may suppress; accepted is not proof of display
            installed=false;return false;
        }catch{return false;}
    }
    public void Dispose(){if(installed)try{var d=Data();ShellNotify(2,ref d);}catch{}finally{installed=false;}}
}

internal sealed class CalendarPrayerAlerts : IDisposable
{
    readonly PrayerReminderEngine engine=new();
    readonly PrayerShellNotification shell;
    readonly MediaPlayer media=new();
    readonly DispatcherTimer stopTimer=new(){Interval=TimeSpan.FromSeconds(1)};
    readonly Action<string> show;
    DateTimeOffset stopAt;
    bool playing;
    public CalendarPrayerAlerts(Window owner,Action<string> status)
    {
        shell=new(owner);show=status;
        stopTimer.Tick+=(_,_)=>{if(playing&&(!PrayerShellNotification.Accepts()||DateTimeOffset.UtcNow>=stopAt))Stop("پخش صدا پایان یافت یا ویندوز اعلان را محدود کرد.");};
        media.MediaFailed+=(_,_)=>Stop("فایل صوتی قابل پخش نیست؛ اعلان بدون صدا باقی می‌ماند.");
        media.MediaEnded+=(_,_)=>Stop("پخش پایان یافت.");
    }
    public void Tick(DateTimeOffset utc,CalendarPrayerTimes.City city,CalendarReminderSettings settings)
    {
        var events=engine.Advance(utc,city,settings.AlertsEnabled,settings.PrayerMask);
        foreach(var prayer in events)
        {
            if(!PrayerShellNotification.Accepts()){
                show(prayer.Name+" • اعلان به‌دلیل وضعیت ویندوز پخش نشد.");continue;}
            var sent=shell.Notify(prayer.Name,prayer.City+" • "+CalendarPrayerTimes.Display(prayer.Instant)+" • محاسبهٔ تقریبی");
            show(prayer.Name+" • "+(sent?"به ویندوز ارسال شد.":"اعلان سیستم در دسترس نیست."));
            if(sent&&settings.AudioEnabled&&settings.Volume>0)Play(settings,TimeSpan.FromMinutes(3));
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
            media.Open(new Uri(prefs.AudioFile,UriKind.Absolute));media.Volume=prefs.Volume;media.Play();
            playing=true;stopAt=DateTimeOffset.UtcNow+maximum;stopTimer.Start();
            show("درخواست پخش صدای محلی ثبت شد. بلندی صدای ویندوز تغییر نکرد.");
        }catch{Stop("پخش فایل صوتی ممکن نیست.");}
    }
    public void Update(CalendarReminderSettings prefs)
    {
        if(playing&&(prefs.Volume==0||!prefs.AudioEnabled||!prefs.AlertsEnabled)){Stop();return;}
        if(playing)media.Volume=prefs.Volume;
        if(!prefs.AlertsEnabled)shell.Dispose();
    }
    public void Stop(string? reason=null)
    {
        stopTimer.Stop();playing=false;try{media.Stop();media.Close();}catch{}
        if(reason!=null)show(reason);
    }
    public void Dispose(){Stop();shell.Dispose();}
}
