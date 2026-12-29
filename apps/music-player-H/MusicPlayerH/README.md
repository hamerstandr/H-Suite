# 🎵 Music Player H - موزیک پلیر حرفه‌ای

## معرفی
Music Player H یک پخش‌کننده موسیقی و ویدیو حرفه‌ای و مدرن برای ویندوز است که با فناوری WPF و C# و .NET 10 توسعه یافته است. این برنامه با طراحی کاربرپسند و امکانات پیشرفته، تجربه‌ای بی‌نظیر از پخش رسانه را ارائه می‌دهد.

## ✨ ویژگی‌های اصلی

### پخش رسانه
- ✅ پشتیبانی از فرمت‌های صوتی: MP3, WAV, FLAC, AAC, OGG, WMA
- ✅ پشتیبانی از فرمت‌های تصویری: MP4, AVI, MKV, MOV, WMV, FLV, WebM
- ✅ کنترل‌های کامل پخش (Play, Pause, Stop, Next, Previous)
- ✅ نوار پیشرفت قابل جستجو
- ✅ کنترل حجم صدا و Mute
- ✅ پخش خودکار ترک بعدی

### لیست پخش
- ✅ افزودن فایل‌های تکی یا چندگانه
- ✅ افزودن کل پوشه به لیست پخش
- ✅ حذف ترک‌های انتخابی
- ✅ پاک کردن کل لیست پخش
- ✅ نمایش اطلاعات ترک (عنوان، هنرمند، آلبوم، مدت زمان)

### اتصال به TrafficWatch
- ✅ اتصال خودکار به سرویس TrafficWatch از طریق Named Pipe
- ✅ **عدم وابستگی**: برنامه بدون TrafficWatch هم به طور کامل کار می‌کند
- ✅ ارسال بلادرنگ اطلاعات آهنگ در حال پخش
- ✅ Heartbeat خودکار هر 30 ثانیه
- ✅ تلاش مجدد برای اتصال در صورت قطع شدن
- ✅ نمایش وضعیت اتصال در UI

### رابط کاربری
- ✅ طراحی مدرن با تم تاریک (Dark Theme)
- ✅ انیمیشن‌های نرم و واکنش‌گرا
- ✅ نمایش ویدیو با کیفیت بالا
- ✅ نشانگر وضعیت اتصال به TrafficWatch

## 🔧 معماری فنی

### تکنولوژی‌ها
- **.NET 10** - آخرین نسخه فریم‌ورک دات‌نت
- **WPF** - برای رابط کاربری دسکتاپ
- **LibVLCSharp** - موتور پخش رسانه قدرتمند
- **CommunityToolkit.Mvvm** - پیاده‌سازی الگوی MVVM
- **Named Pipes** - ارتباط با TrafficWatch

### ساختار پروژه
```
MusicPlayerH/
├── App.xaml                    # تنظیمات برنامه و استایل‌ها
├── App.xaml.cs                 # کد پشت صحنه برنامه
├── MainWindow.xaml             # رابط کاربری اصلی
├── MainWindow.xaml.cs          # کد پنجره اصلی
├── MusicPlayerH.csproj         # فایل پروژه
└── src/
    ├── MainViewModel.cs        # ViewModel اصلی با منطق کسب‌وکار
    ├── TrafficWatchPluginClient.cs  # کلاینت ارتباط با TrafficWatch
    ├── Models/
    │   └── MediaTrack.cs       # مدل ترک رسانه
    └── Converters/
        └── BoolConverters.cs   # مبدل‌های XAML
```

## 🚀 نحوه اجرا

### پیش‌نیازها
- ویندوز 10/11
- .NET 10 SDK
- Visual Studio 2026 (اختیاری)

### اجرای مستقیم
```bash
cd MusicPlayerH
dotnet build
dotnet run
```

### اجرا در Visual Studio
1. پروژه را در Visual Studio 2026 باز کنید
2. مطمئن شوید Target Framework روی net10.0-windows تنظیم شده
3. کلید F5 را بزنید

### اتصال به TrafficWatch (اختیاری)
اگر سرویس TrafficWatch در حال اجرا باشد، برنامه به طور خودکار متصل می‌شود:

```bash
# شروع سرویس TrafficWatch (اگر نصب است)
sc start TrafficWatch
```

برنامه حتی اگر TrafficWatch اجرا نباشد، به طور کامل کار می‌کند.

## 📡 پروتکل ارتباطی با TrafficWatch

### پیام ثبت‌نام
```json
{
  "action": "register",
  "name": "Music Player H",
  "version": "2.0.0",
  "icon": "🎵"
}
```

### پیام استریم داده
```json
{
  "action": "stream_data",
  "timestamp": "2024-01-15T10:30:00.000Z",
  "payload": {
    "type": "now_playing",
    "title": "Bohemian Rhapsody",
    "artist": "Queen",
    "album": "A Night at the Opera",
    "duration": "5:55",
    "progress": 45,
    "isPlaying": true
  }
}
```

### پیام Heartbeat
```json
{
  "action": "heartbeat"
}
```

## 🎯 قابلیت‌های اضافی

- **پخش ویدیو**: نمایش ویدیو با کیفیت بالا در پنجره اصلی
- **Drag & Drop**: (قابل گسترش) کشیدن و رها کردن فایل‌ها
- **کلیدهای میانبر**: (قابل گسترش) کنترل با کیبورد
- **Metadata Reading**: (قابل گسترش) خواندن اطلاعات ID3 از فایل‌های موسیقی
- **Equalizer**: (قابل گسترش) اکولایزر حرفه‌ای
- **Themes**: (قابل گسترش) تم‌های مختلف رنگی

## 🛠️ عیب‌یابی

| مشکل | راه حل |
|------|--------|
| برنامه اجرا نمی‌شود | مطمئن شوید .NET 10 نصب است |
| ویدیو پخش نمی‌شود | کتابخانه‌های LibVLC باید دانلود شوند |
| اتصال به TrafficWatch برقرار نمی‌شود | این طبیعی است - برنامه بدون آن هم کار می‌کند |
| صدا پخش نمی‌شود | حجم صدا را بررسی کنید |

## 📝 مجوز
این پروژه برای اهداف آموزشی و تجاری قابل استفاده است.

## 🤝 مشارکت
از ایده‌ها و پیشنهادات شما استقبال می‌کنیم!

---
**توسعه یافته با ❤️ توسط تیم Music Player H**

## 2.1.0 - Player visual and Windows taskbar update

- Consistent original 16-256px application icon, shared with the H Suite launcher; high-resolution visual asset for the main and Studio windows.
- Compact glass surfaces, visible toolbar labels, responsive split/stacked layout and improved transport controls.
- Native WPF taskbar thumbnail commands: previous, play/pause, stop and next; state-based enablement, track tooltip and progress bar. Commands use the same player, not a second media engine.
- Studio equalizer sliders have a vertical native template and accessible frequency labels. Playback shutdown cancels the meter and disconnects video and media callbacks before disposal.
- QA: Windows self-contained build; five layout sizes (480x480 to 1200x720), native taskbar model states and twice-repeated isolated LibVLC playback with a local silent WAV, including pause/next/previous/stop and Studio opening/closing. No real shell-thumbnail click or public installer certification is claimed.
- Reproduce layout: `MusicPlayerH.exe --test-layout <new-output-dir>`; isolated playback: `MusicPlayerH.exe --test-playback <local-silent-wav> <report-file>`. The latter disables suite bus and companion publishing.
## 2.2.0 Media management and Studio integration

- LibVLC remains the single playback engine. Audio/video selection and folder scan share one allowlist (32 common extensions); this is not a claim that every possible codec, profile or protected stream is supported. Actual local silent audio decode verified AAC, AIFF/PCM, FLAC, M4A/AAC, MP2, MP3, OGG/Vorbis, Opus, WAV/PCM and WMA. Video formats are eligible for local selection but not all codec profiles tested here. Browser Studio stream remains explicitly limited to supported MIME types; no on-the-fly transcode.
- Repeat queue (default), no repeat and repeat track; paused seek, error text and duplicate-free local import. NAudio signal meter remains only for MP3/WAV, not alternate codecs; it is not the playback engine.
- Studio shares the active player and session EQ settings, offers reset and file selection, stops an active stream on track change. Existing pairing/auth policy unchanged.
- DownloadManagerH completion action invokes MusicPlayerH.exe with separate ArgumentList tokens --open-media and the explicit completed local file. Current-user-only named pipe (bounded UTF-8 frame) forwards to an already-running player. A foreground confirmation shows the exact path; accepting enqueues, never automatically plays. UNC/URL/relative/non-media/missing/reparse file paths are rejected. No path is accepted from remote H.Core bus.
- Isolated --test-codecs <fixture-folder> <report> creates no companion publisher or bus, imports explicitly without autoplay, verifies dedup/input rejection, actual playback clock and length ten silent files plus shared EQ and Studio window. Exit 0 after EQ lifetime repair. Initial teardown access violation resolved on final run. Real downloader-to-player UI click and physical Android stream not verified in this branch.
### Film and Persian subtitles refinement

- Video-only actions select an explicit local UTF-8 SRT (2 MiB limit, text/timestamp validation), enable/disable subtitle tracks using LibVLC, and keep the selected file on the in-memory track for replay. UTF-8 decoding is requested; no subtitle search/download. No-video selections fail cleanly.
- Both media and SRT paths reject mapped network volumes, UNC, URLs, relative paths and reparse components from root through leaf; actual local junction fixture denied for both.
- Final isolated `--test-films <folder> <report>` exit 0: generated 320x180 silent AV1/MKV, H.264/MP4, HEVC/MKV, VP8/WebM, VP9/WebM all progressed with video output count 1 and active track 0. Attached Persian UTF-8 SRT to playing H.264, selected track 1 of 2; hide/restore verified. VLC frame snapshot inspected visually with Persian subtitle rendered. No claim for all profiles, 4K performance, DRM or other subtitle formats.