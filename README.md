# H Suite

## وضعیت شاخهٔ اصلی (۱۰ دی ۱۴۰۵)

- **DownloadManagerH 2.1.0**: مرتب‌سازی ستون‌های نام، پیشرفت، گروه، وضعیت، حجم و تاریخ افزودن؛ آیکن پخش LTR و آیکن Firefox اصلاح شده است. افزونهٔ مشترک 3.4.0 با Native Messaging، پیش‌فرض عدم لغو دانلود مرورگر و تأیید صریح واگذاری. [راهنمای مدیر دانلود](apps/DownloadManagerH/README.md).
- **TrafficWatch**: نمایش چهار وضعیت شبکه، شبکهٔ محلی، اینترانت ایران و اینترنت با برچسب رنگی و بررسی دوره‌ای؛ این تشخیص بر مبنای دسترسی به نمونه مقصدها است و تضمین اتصال به همهٔ سایت‌ها نیست. [راهنما](apps/TrafficWatch/README.fa.md).
- **Android 1.0.14 (code 15)**: داشبورد تقویم و ویجت‌ها، مرورگر مستقل از رایانه. [تقویم](android-companion/CALENDAR.fa.md) و [راهنمای همراه](android-companion/README.fa.md).
- آخرین تگ سورس: [v1.2.19](https://github.com/hamerstandr/H-Suite/releases/tag/v1.2.19). تغییرات پس از تگ روی [main](https://github.com/hamerstandr/H-Suite/tree/main) هستند؛ نصب‌کننده و APK آزمایشی با انتشار عمومی معتبر یکسان نیستند. [وضعیت دقیق نسخه‌ها و راهنمای نگهداری](docs/PRODUCT-STATUS.fa.md).


مجموعهٔ نرم‌افزارهای ویندوز با یک مرکز مدیریت، سرور محلی و ابزارهای همراه موبایل.

[نسخه‌ها و دریافت سورس](https://github.com/hamerstandr/H-Suite/releases) · [بسته‌های توسعه‌دهنده](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) · [آزمون‌ها و ساخت ویندوز](https://github.com/hamerstandr/H-Suite/actions/workflows/h-suite.yml)

## تغییرات ۱.۲.۱۹

رابط TrafficWatch یکپارچه شد: داشبورد، تاریخچه، پایش شناور، پنجره جزئیات، تنظیمات، نمودار و اعلان در تم روشن و تیره. ۱۰۰ رندر آزمون و آزمون‌های شروع و Toast موفق بودند؛ پایش واقعی و ثبت ترافیک نصب جدید جداگانه تأیید می‌شوند.

## تغییرات ۱.۲.۱۸

تقویم ویندوز و اندروید با هدر تاریخ سه‌گانه، ساعت عقربه‌ای و دیجیتال، تقویم ماه با نشان مناسبت و تعطیلی، برنامهٔ روز و اوقات شرعی محلی بازطراحی شد. روزهای قمری و اوقات شرعی محاسباتی با برچسب تقریبی نمایش داده می‌شوند. آزمون تقویم ویندوز ۳۲ مورد و ۴۰ رندر بصری، و تقویم Android ۱.۰.۱۴ با ۶۲ آزمون موفق بررسی شدند. ساخت APK خصوصی فقط با کلید قبلی و بدون انتشار عمومی انجام می‌شود.

برای نصب و توسعه، نسخهٔ مرکزی را دنبال کنید. بسته‌های توسعه‌دهندهٔ H.Core و H.UI همچنان نسخهٔ ۱.۲.۱۳ هستند؛ نسخهٔ بستهٔ کتابخانه الزاماً با نسخهٔ نصب‌کننده یکی نیست.

## تغییرات ۱.۲.۱۴

مدیر دانلود اطلاعات فایل را با دکمهٔ «بررسی لینک» از سرور می‌گیرد. در افزونهٔ ۳.۴.۰ ابتدا منوی دانلود رسمی قسمت را باز کنید و سپس «بررسی ویدیوی این زبانه» را بزنید. در پخش‌کننده با Ctrl+M میان نمای کامل و فشرده جابه‌جا شوید.

## دانلود و نصب

**توسعهٔ نسخهٔ ۱.۲.۱۹** در شاخهٔ `main` ادامه دارد. [تغییرات ۱.۲.۱۹](docs/releases/v1.2.19.md) را ببینید. نسخهٔ ۱.۲.۱۹ نیز پیش‌انتشار سورس است. نصب‌کنندهٔ عمومی مورد اعتماد برای ۱.۲.۱۹ هنوز تأیید نشده است. فایل‌های QA را نصب نکنید.

در استودیو، بخش «شخصی‌سازی و به‌روزرسانی»، گزینهٔ «بررسی به‌روزرسانی مجموعه» انتشار پایدار را بررسی می‌کند. بررسی هنگام شروع اختیاری است. دریافت و نصب به انتخاب جداگانه نیاز دارند. در استودیو و تنظیمات مدیر دانلود می‌توانید جهت پنجره را مستقل از زبان فارسی انتخاب کنید. پیش‌فرض LTR است.

### دریافت نسخهٔ آزموده‌شده برای توسعه

1. به [Releases](https://github.com/hamerstandr/H-Suite/releases) بروید و نسخهٔ `v1.2.19` را انتخاب کنید. از Assets، گزینهٔ Source code (zip) را بگیرید؛ یا از Git استفاده کنید.
2. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) را از Microsoft نصب کنید. برای پایش شبکه در TrafficWatch، [Npcap رسمی](https://npcap.com/#download) لازم است؛ فقط با تأیید خودتان نصب کنید.
3. فایل ZIP را استخراج کنید. در PowerShell داخل پوشه اجرا کنید:

```powershell
dotnet build H-Suite.slnx -c Release
./HSuite/Test.ps1
dotnet run --project HSuite/Center -c Release
```

برای ساخت از Git: `git clone --branch v1.2.19 https://github.com/hamerstandr/H-Suite.git` و سپس همان مراحل. در اجرای سورس، برنامه‌های جانبی را می‌توانید جداگانه از پروژهٔ خود اجرا کنید.

### نصب نسخهٔ عمومی، هنگامی که فایل نصب امضاشده منتشر شد

از همان صفحهٔ Releases فایل `H-Suite-Setup.exe` و هش منتشرشدهٔ `SHA256.txt` را دریافت کنید. پیش از اجرا، هش و اعتبار امضای فایل را در PowerShell بررسی کنید:

```powershell
Get-FileHash .\H-Suite-Setup.exe -Algorithm SHA256
Get-AuthenticodeSignature .\H-Suite-Setup.exe | Select-Object Status,StatusMessage
```

هش باید با هش رسمی همان نسخه برابر و وضعیت امضا `Valid` باشد. اگر فایل معتبر نیست یا Windows دربارهٔ ناشر هشدار می‌دهد، نصب را متوقف کنید. گواهی آزمایشی را به Trusted Root اضافه نکنید و هشدار امنیتی را دور نزنید. پس از تأیید، برنامه‌های H Suite را ببندید و ویزارد نصب را اجرا کنید. سپس از Start → H Suite وارد مرکز شوید. نصب‌کنندهٔ کامل در صورت همراه‌داشتن APK امضاشده، امکان دریافت برنامهٔ همراه Android از مرکز را دارد. برای جفت‌سازی امن گوشی [راهنمای راه‌اندازی](HSuite/README.md) را بخوانید.

### GitHub Packages (برای توسعه‌دهندگان، نه نصب‌کنندهٔ ویندوز)

بسته‌های NuGet `hamerstandr.HSuite.Core` و `hamerstandr.HSuite.UI` با نسخهٔ `1.2.13` برای `.NET 10` روی ویندوز آماده شده‌اند. وضعیت واقعی انتشار را در [Packages](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) بررسی کنید؛ انتشار و سطح دسترسی به مجوز GitHub وابسته است. پس از نمایش بسته و مجاز بودن حساب، منبع NuGet `https://nuget.pkg.github.com/hamerstandr/index.json` را طبق [راهنمای رسمی GitHub](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry) اضافه کنید. توکن را در سورس، README یا فایل عمومی ذخیره نکنید. این دو کتابخانه جایگزین فایل Setup نیستند.

## مرورگر و تقویم اندروید (نسخهٔ ۱.۰.۱۴)

- مرورگر با اینترنت گوشی و بدون نیاز به رایانه کار می‌کند؛ نشانک‌ها و تاریخچهٔ محلی حتی بدون اینترنت دیده می‌شوند. بازکردن لینک‌های جدید به اینترنت نیاز دارد و ارسال دانلود به رایانه فقط با اتصال مجاز ممکن است.
- [تقویم شمسی و اوقات شرعی آفلاین](android-companion/CALENDAR.fa.md): انتخاب شهر، رویداد/یادداشت محلی، ویجت صفحه اصلی، روش محاسبه قابل تنظیم و اعلان اختیاری. برای اذان کامل، فایل مجاز خود را از گوشی انتخاب کنید؛ پخش پیش‌فرض خاموش است. زمان‌های محاسبه‌شده تقریبی‌اند و جایگزین تقویم رسمی نیستند.
- ظاهر شیشه‌ای هماهنگ، حالت روشن و تیره، کنتراست و کنترل‌های قابل خواندن در صفحه‌های کوچک.
## ابزارهای جدید نسخهٔ ۱.۲.۱۱

- [مرکز دانلود، مرورگر و اشتراک اندروید](docs/ANDROID-DOWNLOAD-CENTER.fa.md): واگذاری لینک مستقیم عمومی به مدیر دانلود رایانه، نمایش صف زنده، استریم، دریافت و تفکیک حذف سابقه از انتقال فایل به سطل بازیافت.
- [اتصال مجدد گوشی مورد اعتماد](docs/TRUSTED-RECONNECT.fa.md): ثبت صریح فقط یک گوشی در شبکهٔ محلی، محدودهٔ انتخابی و لغو اعتماد. کنترل عادی و عملیات مجاز دانلود می‌توانند با تأیید گوشی انجام شوند؛ انتقال فایل به سطل بازیافت و تبادل کلیپ‌بورد همچنان تأیید رایانه می‌خواهند. اجرای H Studio و همان نشانی شبکه لازم است.
- [H.Calendar — تقویم شمسی](HSuite/Calendar/README.fa.md): رویداد و یادداشت شخصی آفلاین، مناسبت‌های منتخب رسمی ایران و شیعه برای سال‌های ۱۴۰۵/۱۴۰۶، انتقال صریح رویداد به ToDoHWork2 بدون ورود تکراری؛ دریافت خودکار مناسبت‌های سال جاری از Time.ir با کش آفلاین و منبع مشخص.

## تصاویر واقعی رابط برنامه‌ها

رندرهای زیر از کنترل‌های واقعی WPF نسخهٔ یکپارچهٔ H Suite در [کامیت `4e8706fc`](https://github.com/hamerstandr/H-Suite/commit/4e8706fc4a4173dac96b1ba68827c1c5a626b4d8)، با دادهٔ آزمایشی در محیط ایزولهٔ ویندوز به دست آمده‌اند. [چهار کار موفق مرکز، پایش، موسیقی و دفتر کار در CI](https://github.com/hamerstandr/H-Suite/actions/runs/52500021182) و [آزمون تصویری موفق مدیر دانلود](https://github.com/hamerstandr/H-Suite/actions/runs/52500535142) قابل بررسی‌اند. این تصاویر دادهٔ کاربران واقعی ندارند و به‌معنی تأیید نصب یا ارتباط گوشی نیستند. در خروجی‌های آینه‌ای موسیقی و دفتر کار، فقط جهت افقی اصلاح شده است.

### مرکز و راه‌اندازی

| نمای بزرگ | نمای فشرده |
| --- | --- |
| ![مرکز برنامه‌ها با کارت‌های فارسی](docs/screenshots/center-wide.png) | ![مرکز برنامه‌ها در پنجرهٔ فشرده](docs/screenshots/center-compact.png) |
| راه‌اندازی | کنترل همراه |
| ![ویزارد راه‌اندازی H Suite](docs/screenshots/center-wizard.png) | ![صفحهٔ کنترل همراه آزمایشی](docs/screenshots/center-remote.png) |

### برنامه‌های مجموعه

| TrafficWatch | Music Player H |
| --- | --- |
| ![نمای آزمایشی رابط پایش](docs/screenshots/traffic-monitor.png) | ![پخش‌کنندهٔ موسیقی با صف آزمایشی](docs/screenshots/music-wide.png) |
| [داشبورد پایش](docs/screenshots/traffic-dashboard.png) | [نمای فشردهٔ پخش‌کننده](docs/screenshots/music-compact.png) |
| **DownloadManagerH** | **ToDoHWork2** |
| ![مدیر دانلود با دادهٔ آزمایشی و تم تیره](docs/screenshots/download-main.png) | ![دفتر کار با وظایف آزمایشی](docs/screenshots/todo-wide.png) |
| [تم روشن مدیر دانلود](docs/screenshots/download-light.png) · [پنجره افزودن دانلود](docs/screenshots/download-add.png) | [نمای فشردهٔ دفتر کار](docs/screenshots/todo-compact.png) |

## شروع کار

۱. از Start، برنامهٔ **H Suite** را باز و «راه‌اندازی سرور H Suite» را انتخاب کنید. سرور تنها برای حساب جاری ویندوز فعال است. این کار یک درگاه عمومی اینترنت باز نمی‌کند.

۲. پخش‌کننده، دانلود منجر، دفتر کارها یا TrafficWatch را اجرا کنید. برنامه‌ها هر چند ثانیه وضعیت خود را ثبت می‌کنند. با گذشت ۱۶ ثانیه از آخرین گزارش، نام برنامه از فهرست فعال‌ها حذف می‌شود.

۳. با دکمه‌های مرکز، پخش و صف دانلودهای قابل‌ادامه را کنترل کنید. **TrafficWatch نیز یک کلاینت است** و نیازی نیست برای ارتباط دیگر برنامه‌ها باز باشد. توقف سرور یا خروج از مرکز مسیر کنترل را می‌بندد. کار مستقل برنامه‌ها ادامه دارد.

برای دیدن فهرست روی گوشی، پس از شروع سرور دکمهٔ **ساخت داشبورد HTTPS برای گوشی** را انتخاب کنید. تنظیم نشانی، گواهی و جفت‌سازی یک‌بارمصرف مطابق [راهنمای همراه](HSuite/README.md) است. این صفحه فقط وضعیت را می‌خواند. برای کنترل از H.Remote استفاده کنید. هر بار یک نشست روی پورت ۱۷۴۸۴ فعال می‌شود.

## پروژه‌های مرتبط

| مخزن اصلی | کد داخل مجموعه | آخرین پیش‌انتشار سورس | بستهٔ توسعه | نقش |
| --- | --- | --- | --- | --- |
| [TrafficWatch](https://github.com/hamerstandr/TrafficWatch) | [سورس](apps/TrafficWatch/) | [v2.1.0-preview.1](https://github.com/hamerstandr/TrafficWatch/releases/tag/v2.1.0-preview.1) · [همه](https://github.com/hamerstandr/TrafficWatch/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=TrafficWatch) · `hamerstandr.TrafficWatch.Dashboard.Source` (`2.1.0-preview.1`) | نمایش مصرف و ارسال فرمان از پنجرهٔ مانیتورینگ |
| [music-player-H](https://github.com/hamerstandr/music-player-H) | [سورس](apps/music-player-H/) | [v2.0.0-source-preview.1](https://github.com/hamerstandr/music-player-H/releases/tag/v2.0.0-source-preview.1) · [همه](https://github.com/hamerstandr/music-player-H/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=music-player-H) · `HSuite.MusicPlayerH.Protocol.V1` (`2.0.0-preview.1`) | پخش صوت و ویدیو، گزارش درصد زمان و دریافت فرمان |
| [DownloadManagerH](https://github.com/hamerstandr/DownloadManagerH) | [سورس](apps/DownloadManagerH/) | [v2.0.0-source.1](https://github.com/hamerstandr/DownloadManagerH/releases/tag/v2.0.0-source.1) · [همه](https://github.com/hamerstandr/DownloadManagerH/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=DownloadManagerH) · `hamerstandr.DownloadManagerH.Statistics` (`2.0.0-preview.1`) | گزارش تعداد موارد و کنترل صف دانلود |
| [ToDoHWork2](https://github.com/hamerstandr/ToDoHWork2) | [سورس](apps/ToDoHWork2/) | [v1.0.0-preview.1](https://github.com/hamerstandr/ToDoHWork2/releases/tag/v1.0.0-preview.1) · [همه](https://github.com/hamerstandr/ToDoHWork2/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=ToDoHWork2) · `Hamed.ToDoHWork2.Source` (`1.0.0-preview.1`) | مدیریت دفترهای کار و گزارش تعداد دفترهای باز |

نسخه‌های مستقل هر پروژه ممکن است با نسخهٔ داخل H Suite متفاوت باشند. برای تجربهٔ یکپارچه، نسخهٔ H Suite را از [Releases مجموعه](https://github.com/hamerstandr/H-Suite/releases) دریافت کنید. چهار پیش‌انتشار سورس و چهار بستهٔ توسعهٔ بالا در GitHub منتشر شده‌اند. بسته‌های توسعه (کتابخانه یا مرجع سورس) نصب‌کننده نیستند و سطح دسترسی آن‌ها تابع تنظیمات GitHub Packages است. برای نصب عمومی، منتظر فایل Setup با امضای معتبر بمانید. توضیحات نسخه‌های مستقل را در هر README و Release بررسی کنید.

پنجره‌های H.Focus، H.Notes، H.Storage، H.Drop، H.Clipboard، H.Gallery و H.Remote در [H.Center](HSuite/Center/) قرار دارند و باز بودن خود را به سرور اعلام می‌کنند. [H.Core](HSuite/H.Core/) مسئول ارتباط و [H.UI](HSuite/H.UI/) مسئول تم و گزارش وضعیت است.

## مرزهای دسترسی

سرور از Named Pipe محدود به حساب ویندوز استفاده می‌کند. فرایندهای دیگر با همان حساب می‌توانند پیام بفرستند. دادهٔ وضعیت فقط شناسه و یک عدد است. سرور مرکزی اجازهٔ اجرای دستور دلخواه یا دسترسی به فایل‌های رایانه نمی‌دهد.

پخش فایل و ابزارهای جفت‌شده از سرویس‌های HTTPS جداگانه با مجوز و زمان انقضای خود استفاده می‌کنند. برای قطع انتقال فایل یا صدا پنجرهٔ اشتراک مربوطه را ببندید. H.Remote فرمان‌های خود را از سرور مرکزی عبور می‌دهد.

## ساخت از یک مخزن

```powershell
git clone https://github.com/hamerstandr/H-Suite.git
cd H-Suite
dotnet build H-Suite.slnx -c Release
./HSuite/Test.ps1
dotnet run --project HSuite/Center -c Release
```

نیازمند ویندوز و .NET 10 SDK. برای دسترسی به میانبرها و اجرای همهٔ برنامه‌ها از مرکز، بستهٔ نصب‌شده را استفاده کنید. در اجرای مستقیم از سورس، برنامه‌های جدا را از پروژه‌های خودشان اجرا کنید. [گردش کار ویندوز](.github/workflows/h-suite.yml) فقط همین مخزن را دریافت می‌کند.

[نسخهٔ اولیهٔ هر چهار درخت فایل](https://github.com/hamerstandr/H-Suite/tree/3c6a67069ac41dc6af26922e72c7b8ba4dd12dda/apps) پیش از ادغام کتابخانه‌ها در تاریخچه نگهداری شده است. این مخزن مستقل است و تغییرات دیگر مخزن‌ها به‌صورت خودکار وارد آن نمی‌شوند.
