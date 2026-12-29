# H Suite برای Windows x64

[آخرین ساخت‌ها](https://github.com/hamerstandr/H-Suite/actions/workflows/h-suite.yml) · [پخش‌کننده](https://github.com/hamerstandr/music-player-H) · [دانلود](https://github.com/hamerstandr/DownloadManagerH) · [دفترها](https://github.com/hamerstandr/ToDoHWork2)

## راه‌اندازی

۱. [راهنمای دانلود و نصب در README اصلی](../README.md#دانلود-و-نصب) و [Releases](https://github.com/hamerstandr/H-Suite/releases) را بررسی کنید. نسخهٔ ۱.۲.۱۰ پیش‌انتشار سورس است؛ نصب‌کنندهٔ عمومی مورد اعتماد هنوز عرضه نشده است. خروجی Windows Actions از نوع QA با امضای خودامضاست و صرفاً برای آزمون کنترل‌شدهٔ توسعه‌دهنده است، نه نصب عمومی. در صورت وجود هش رسمی، آن را با `Get-FileHash` و امضای قابل اعتماد را با `Get-AuthenticodeSignature` بررسی کنید؛ اگر معتبر نیست، نصب نکنید.

۲. پس از نصب معتبر، از منوی Start پوشهٔ H Suite را باز کنید. **H.Center** برنامه‌ها، انتخاب رنگ و بررسی نسخه را یکجا دارد. **H.Focus** زمان‌سنج ۲۵ و ۵ دقیقه‌ای است و **H.Notes** یک دفترچهٔ متنی با ذخیره هنگام خروج در `%LOCALAPPDATA%\HSuite\notes.txt` است. این دو ابزار با همان فایل اجرایی مرکز و پارامترهای `focus` و `notes` اجرا می‌شوند. داده‌های دفترهای ToDoHWork2 جدا می‌مانند.

۳. بررسی نسخه در مرکز، اجرای موفق جدیدتر GitHub Actions را پیدا می‌کند. خروجی‌های CI ممکن است منقضی شوند و لزوماً نسخهٔ رسمی عمومی نیستند. ZIP را تنها پس از بررسی منبع، هش و امضای معتبر همان انتشار نصب کنید. بستهٔ محلی QA و گواهی آزمایشی را منتشر یا به‌عنوان ناشر قابل اعتماد ثبت نکنید.

## کنترل و حریم خصوصی

- در H.Center گزینهٔ راه‌اندازی سرور را انتخاب کنید. در زبانهٔ **H Suite** فرمان‌های پخش، توقف، قبلی و بعدی و مکث یا ادامهٔ کل صفِ قابل ادامه در دسترس هستند. فرمان موفق به معنی پذیرش است، پایان دانلود را تضمین نمی‌کند.
- برنامه‌ها باید با حساب ویندوز یکسان و سطح دسترسی سازگار باز باشند. هر پردازهٔ همین حساب می‌تواند هنگام فعال بودن گزینه فرمان‌های مجاز را ارسال کند. این گزینه را روی حساب مشترک روشن نگذارید.
- جدول مصرف، ارسال و دریافت منتسب به نام پردازه‌ها از زمان شروع برنامه را برحسب بایت نشان می‌دهد. درایور سازگار Npcap، آداپتور فعال و مجوز ثبت ترافیک لازم است. مبنا بسته‌های IPv4 و TCP/UDP شناسایی‌شده است. ترافیک محلی هم می‌تواند شمرده شود و پردازه‌های بسته‌شده یا ناشناخته ممکن است دقیق تفکیک نشوند.
- داشبورد وب قدیمی فقط روی 127.0.0.1 گوش می‌دهد. در صورت فعال بودن احراز هویت، درخواست به هدر `Authorization: Bearer <token>` نیاز دارد. مرورگر عادی این هدر را خودکار اضافه نمی‌کند. توکن در تنظیمات کاربر ذخیره می‌شود. برای پخش روی گوشی این سرویس را روشن نکنید.

## پخش روی گوشی

در Music Player H یک فایل صوتی محلی MP3، WAV، FLAC، M4A یا OGG را پخش و **Equalizer · Mobile** را باز کنید. پشتیبانی از قالب به مرورگر گوشی بستگی دارد. برای اولین آزمون MP3 مناسب است.

یکی از دو مسیر زیر را پیش از شروع اشتراک آماده کنید.

- **پراکسی خصوصی HTTPS** — روی رایانه یک نشانی HTTPS خصوصی با گواهی معتبر برای گوشی و مقصد `http://127.0.0.1:17483` داشته باشید. همهٔ مسیرها، هدرهای Range و X-Pair و کوکی را عبور دهید. این نشانی را عمومی نکنید.
- **شبکهٔ محلی با TLS** — گواهی سرور دارای کلید خصوصی را در Current User → Personal ویندوز نصب کنید. گواهی باید برای IP یا نام میزبان مورد استفاده در گوشی معتبر باشد. پیش از اجرای پخش‌کننده، نمونهٔ زیر را با IP خصوصی کارت شبکه و اثرانگشت گواهی خودتان تنظیم کنید.

```powershell
$env:HSUITE_LAN_IP = '192.168.1.20'
$env:HSUITE_TLS_CERT = 'YOUR_CERTIFICATE_THUMBPRINT'
& "$env:LOCALAPPDATA\Programs\H Suite\Player\MusicPlayerH.exe"
```

فقط روی شبکهٔ مورداعتماد، دسترسی فایروال به TCP 17483 را به گوشی موردنظر محدود کنید. گواهی نامعتبر را نپذیرید. اکنون **Share current audio** را بزنید. نشانی HTTPS را روی گوشی باز و کد یک‌بارمصرف را وارد کنید. پخش از مرورگر مستقل است و جابه‌جایی زمان پخش از طریق Range انجام می‌شود. طیف صدا، زمان‌سنج تمرکز و تخمین زمان دانلود نیز در همین صفحه هستند.

هر نشست فقط فایل انتخاب‌شده هنگام شروع را تا ۳۰ دقیقه برای یک نشست مرورگر سرو می‌کند. عوض‌کردن آهنگ رایانه آن را تغییر نمی‌دهد. برای قطع، Stop sharing را بزنید یا پنجرهٔ اکولایزر را ببندید. گیرنده می‌تواند فایل دریافتی را ذخیره کند.

## توسعه

- پروژه‌های H.Core و H.UI در همین پوشه بین تمام برنامه‌ها مشترک هستند.
- برای آزمون محلی روی ویندوز با SDK 10 از ریشهٔ مخزن `./HSuite/Test.ps1` را اجرا کنید. آزمون وب‌سرور صوتی در `apps/music-player-H/HSuite/Tests` قرار دارد.
- برای ساخت محلی، Inno Setup 6، PowerShell 7، متغیرهای GITHUB_RUN_NUMBER و GITHUB_RUN_ID و مسیر کاری ریشهٔ H-Suite لازم است. Build.ps1 نصب آزمایشی خودکار دارد. آن را در ماشین آزمایش اجرا کنید.

## نسخهٔ ۱٫۲ و ابزارهای همراه

در H.Center ابتدا سرور مجموعه را راه‌اندازی کنید. برای داشبورد فقط خواندنی از دکمهٔ «ساخت داشبورد HTTPS برای گوشی» استفاده کنید. برای سایر قابلیت‌ها از بخش Mobile فقط ابزار موردنیاز را باز کنید. نشست‌ها از پورت مشترک 17484 استفاده می‌کنند. ابتدا نشست قبلی را ببندید. برای اتصال مستقیم، متغیرهای HSUITE_LAN_IP و HSUITE_TLS_CERT طبق دستور پخش موسیقی را پیش از اجرای H.Center تنظیم کنید. نشانی HTTPS را با نام معتبر روی گواهی تطبیق دهید. در مسیر جایگزین، پراکسی خصوصی HTTPS باید به 127.0.0.1:17484 وصل باشد. نشانی پراکسی را در پنجره وارد کنید. نشانی عمومی یا سرور شخص دیگری را وارد نکنید.

QR تنها برای جفت‌سازی یک مرورگر و یک ابزار معتبر است. نشست پس از ۱۵ دقیقه یا بستن پنجره پایان می‌یابد. پس از تازه‌سازی صفحه، یک نشست جدید بسازید.

- **H.Drop** فایل‌های انتخابی رایانه را دانلود کنید. در جهت معکوس، هر بار یک فایل حداکثر ۲۵۶ مگابایتی را بفرستید و مسیر تازه‌ای برای ذخیره روی رایانه انتخاب کنید.
- **H.Clipboard** متن تا ۸۱۹۲ نویسه با تأیید جداگانه در هر جهت منتقل می‌شود. از ارسال رمز عبور و متن حساس خودداری کنید.
- **H.Gallery** عکس‌های منتخب JPG و PNG و WebP در دسترس گوشی هستند. فایل اصلی و فرادادهٔ عکس‌ها در دسترس گیرنده‌اند.
- **H.Remote** در صورت روشن بودن سرور H Suite و اجرای برنامه‌ها، کنترل پخش و صف قابل‌ادامه را در اختیار گوشی جفت‌شده قرار می‌دهد.
- **H.Storage** روی رایانه به‌صورت خواندنی حجم منطقی پوشه و ۱۰۰ فایل بزرگ را بررسی می‌کند. مسیرهای غیرقابل‌دسترسی و پیوندها کنار گذاشته می‌شوند.

در پنجره‌های معمولی WPF ویندوز ۱۱ سازگار، گوشه‌های گرد و پس‌زمینهٔ بومی DWM درخواست می‌شود. پنجره‌های شفاف، حالت کنتراست بالا و قالب‌های دارای پس‌زمینهٔ ثابت ممکن است ظاهر متفاوت داشته باشند.

## امضا و نصب آزمایشی

ساخت ابری در هر اجرا کلید موقت و غیرقابل‌صدور می‌سازد و پس از امضا کلید را حذف می‌کند. فایل H-Suite.cer عمومی است و H-Suite-Setup.sig امضای جداگانهٔ نصب‌کننده است. گواهی آزمایشی را به ریشه‌های مورد اعتماد اضافه نکنید. برای هویت محلی پایدار، [New-SigningFiles.ps1](New-SigningFiles.ps1) را یک بار در PowerShell ویندوز اجرا کنید. کلید در CurrentUser/My می‌ماند. برای ساخت‌های محلی بعدی HSUITE_SIGNING_THUMBPRINT را به مقدار thumbprint.txt در پوشهٔ محلی HSuite/Signing تنظیم کنید.

برای نصب آزمایشی از پوشهٔ استخراج‌شدهٔ بسته، هش نصب‌کننده را از سطر INSTALLER_SHA256 اجرای موفق همان نسخه بردارید. پس از اطمینان از منبع فایل‌ها، دستور زیر را با مقدار واقعی اجرا کنید.

```powershell
.\Install-HSuite.ps1 -ExpectedSha256 'SHA256_FROM_WINDOWS_BUILD' -TestWindows
```

برای آزمون دوباره بدون نصب، Test-Laptop.ps1 گزارش باز شدن پنجره‌های مرکز را در پوشهٔ موقت ویندوز ذخیره می‌کند. آزمون درایور شبکه و اتصال واقعی گوشی جداگانه است.

### Local discovery for Android

When the user explicitly starts the secure Android pairing window, H.Center offers three entry routes: manually enter the displayed private IP/port and certificate fingerprint/one-time code, scan the displayed QR, or find the private address using Android's automatic scan. Discovery uses only UDP 17485: ASCII `HSUITE_DISCOVER_1` and a unicast ASCII response `HSUITE_FOUND_1|IPv4|17484`. It never exposes a device name, certificate fingerprint, code, session token, file, or other data. The receiver checks the selected network interface, on-subnet private source, destination, exact request, and bounded rate. Discovery stops on the first valid pairing request, expiration or window close. It is not authentication: the normal pinned HTTPS, one-time code and explicit desktop approval remain mandatory. No firewall rules or network profiles are changed. Networks that block UDP broadcasts or incoming traffic may need QR/manual entry (or an explicitly configured trusted network). Never allow arbitrary incoming connections or ignore certificate mismatches.

### H.Remote: stream one selected local track
Start native Android pairing in a private H.Remote window, choose whether to share one supported audio file (MP3, WAV, FLAC, OGG, M4A or AAC up to 256 MiB), then approve the phone. Phone playback of that file is independent; to hear the same song as the PC, choose that song on the PC and in the H.Remote picker. This is not a recording or a broadcast of the PC's system audio and is not synchronized to its playback position. The existing remote play/pause, next, previous and stop commands still control Music Player H through the central bus. No other tracks, library paths or microphone data are exposed.
The HTTPS session returns only the audio file basename and availability; authenticated same-session GET /audio supports byte ranges and keeps the originally selected file read-only for that session. Closing the window/expiry closes the file. If no file is selected, the session is not H.Remote, or it is not native pairing with desktop approval, /audio is unavailable. The phone must still validate the pairing certificate, present the one-time pairing code, and receive desktop approval.
QA: --test-suite also exercises a synthetic local PCM silence fixture over paired loopback HTTPS and verifies complete/parallel byte ranges, denied unauthorized/cross-site/out-of-range access, exact H.Drop download/upload bytes and upload approval. Set HSUITE_MEDIA_SMOKE_ONLY=1 to run just this isolated media/file test on ephemeral loopback ports (no firewall changes, existing LAN service unaffected).
## نصب و راه‌اندازی مرحله‌ای (Windows + Android)

- فایل `H-Suite-Setup.exe` به شکل ویزارد نمایش داده می‌شود: خوش‌آمد، بررسی پیش‌نیازها، مسیر نصب، انتخاب میان‌بر، نصب و راه‌اندازی گوشی. اسکریپت نصب و به‌روزرسانی عادی نیز همین ویزارد را باز می‌کنند؛ تنها `-Silent` یا `-TestWindows` برای اجرای صریح غیرتعاملی هستند.
- ویندوز ۶۴ بیتی و نسخهٔ سازگار لازم است. برنامه‌ها self-contained هستند و Runtime جداگانهٔ .NET لازم نیست. Npcap برای ضبط بستهٔ TrafficWatch اختیاری است؛ فقط حضور درایور/DLL بررسی می‌شود، نه کارکرد واقعی ضبط. ویزارد لینک رسمی [Npcap](https://npcap.com/#download) و بررسی مجدد دارد. [مجوز رایگان](https://npcap.com/guide/index.html) اجازهٔ توزیع مجدد و نصب خاموش را نمی‌دهد؛ بنابراین درایور یا ابزارهای نصب آن در بسته گنجانده نمی‌شوند. کاربر نصب رسمی درایور و مجوز آن را شخصاً تأیید می‌کند.
- در H.Center روی «راه‌اندازی و اتصال گوشی» بزنید؛ مرحلهٔ اول بررسی سیستم، مرحلهٔ دوم فایل APK تأییدشده (در صورت وجود در بسته)، مرحلهٔ سوم انتخاب ابزار و جفت‌سازی است. فایل APK را از همان برنامه ذخیره کنید و روی گوشی منتقل کنید. نصب APK و مجوز دوربین یا تنظیمات امنیتی گوشی خودکار نیست.
- همهٔ ۲۲ آیکن PNG و ICO اختصاصی H Suite در `Center/icons` و پیاده‌سازی قابل‌بازتولید در `Generate-Icons.py` هستند؛ بدون فونت/تصویر خارجی. فایل‌های تولیدشده در مخزن موجودند، بنابراین Pillow هنگام نصب یا اجرا لازم نیست.
- در بستهٔ کامل، APK امضاشده در `Android/H-Suite-Companion.apk` و SHA-256 آن در فایل کنار APK قرار دارد. بستهٔ ویندوز فقط APK ارائه‌شده با شناسهٔ `ir.hsuite.companion`، همان اثرانگشت عمومی گواهی قبلی و امضای v2/v3 را می‌پذیرد. هیچ کلید خصوصی یا رمز امضا منتقل نمی‌شود. برنامهٔ ویندوز از manifest بسته و SHA-256 برای تشخیص نبودن یا تغییر APK استفاده می‌کند.
- اجرای CI معمولی بدون APK امضاشده، یک بیلد فقط ویندوز می‌سازد و در ویزارد صریحاً اعلام می‌شود. در این حالت حتی اگر APK قدیمی در مسیر نصب موجود باشد، گزینهٔ دریافت از خود برنامه غیرفعال می‌شود. برای انتشار کامل، مالک انتشار APK تازهٔ هم‌امضا را روی ماشین خودش تحویل می‌دهد:

```powershell
$env:ANDROID_SDK_ROOT = 'C:\path\to\Sdk'
# اجرا از ریشه مخزن؛ شمارهٔ نسخه/بیلد را متناسب با انتشار تنظیم کنید.
.\HSuite\Build.ps1 -AndroidApk 'C:\path\to\signed-companion.apk' -RequireAndroid -InnoCompiler 'C:\path\to\ISCC.exe' -BuildNumber 100 -BuildId 0 -SkipInstallTest
```

`-SkipInstallTest` فقط برای تولید بسته بدون نصب روی لپ‌تاپ است. `-BuildId 0` نشان‌دهندهٔ بیلد محلی و نه شناسهٔ یک انتشار GitHub تأییدشده است. ابزار رسمی Inno Setup را از [وب‌سایت سازنده](https://jrsoftware.org/inno-setup/downloads) دریافت و امضای آن را بررسی کنید؛ مجوز تجاری یا استفادهٔ غیرتجاری طبق شرایط سازنده است. در حالت کامل یا Windows-only، پس از انتخاب انتشار، ویزارد واقعی را روی سیستم تست و سپس نسخه را منتشر کنید.

آزمون بدون شبکهٔ ویزارد: `dotnet run --project HSuite/Center -c Release -- --test-wizard` (آیکن‌های دوفرمتی، تغییر عنوان دکمه، مسیر ۳ مرحله، نبودن/قدیمی بودن و خراب‌شدن APK). این آزمون، نصب روی گوشی یا انتقال واقعی را تأیید نمی‌کند.

### ساخت محلی QA ویندوز بدون Windows SDK

گزینهٔ صریح `-UseLocalQaSigning` فقط برای آزمون محلی است و به معنای انتشار یا تأیید امنیتی ویندوز نیست. در CI یا با شناسهٔ بیلد GitHub غیرصفر، بدون `-SkipInstallTest` یا با هویت امضای تولید موجود، رد می‌شود. در صورت نبودن SignTool رسمی، فقط یک گواهی موقتی غیرقابل‌خروج با نام «H Suite Local QA Test Only» در CurrentUser/My ساخته و با Authenticode امضا می‌شود؛ امضاکنندهٔ تعبیه‌شده و SHA-256 فایل قبل و بعد از اعتبارسنجی/بسته‌بندی تطبیق داده می‌شوند. وضعیت اعتماد Windows برای گواهی خودامضا ممکن است UnknownError یا NotTrusted باشد. هیچ گواهی به Trusted Root یا Trusted Publisher افزوده نمی‌شود؛ فایل کلید موقتی پس از ساخت، حتی با شکست ساخت، حذف می‌شود. بسته با `LOCAL-QA-UNTRUSTED-SIGNING.txt` برچسب می‌خورد و هرگز نباید به عنوان انتشار عمومی یا قابل اعتماد معرفی شود. هش اشتباه، تغییر فایل یا امضاکنندهٔ متفاوت پذیرفته نمی‌شود. به هشدارهای ویندوز احترام بگذارید.

برای مثال فقط روی ماشین توسعه:

```powershell
.\HSuite\Build.ps1 -AndroidApk 'C:\path\to\signed-companion.apk' -RequireAndroid -InnoCompiler 'C:\path\to\verified\ISCC.exe' -BuildId 0 -BuildNumber 100 -UseLocalQaSigning -SkipInstallTest
```

برای CI و نسخهٔ قابل انتشار همچنان SignTool موجود در Windows SDK و مسیر امضای معمول لازم است. از پوشهٔ خروجی QA برای ساخت عمومی استفاده نکنید.
