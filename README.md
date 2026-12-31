# H Suite

## وضعیت شاخهٔ اصلی (۱۰ دی ۱۴۰۵)

- **DownloadManagerH 2.1.0**: مرتب‌سازی ستون‌های نام، پیشرفت، گروه، وضعیت، حجم و تاریخ افزودن؛ آیکن پخش LTR و آیکن Firefox اصلاح شده است. افزونهٔ مشترک 3.4.0 با Native Messaging، پیش‌فرض عدم لغو دانلود مرورگر و تأیید صریح واگذاری. [راهنمای مدیر دانلود](apps/DownloadManagerH/README.md).
- **TrafficWatch**: نمایش چهار وضعیت شبکه، شبکهٔ محلی، اینترانت ایران و اینترنت با برچسب رنگی و بررسی دوره‌ای؛ این تشخیص بر مبنای دسترسی به نمونه مقصدها است و تضمین اتصال به همهٔ سایت‌ها نیست. [راهنما](apps/TrafficWatch/README.fa.md).
- **Android 1.0.24 (code 25)**: حفظ نشست امن با برگشت، تشخیص قطع و بازیابی اتصال، وضعیت مجموعه از کنترل و اشتراک؛ مرورگر مستقل با نوار فشردهٔ آیکن‌ها و توضیح ابزار؛ تقویم آفلاین، تم روشن و تیرهٔ ماندگار، ابزارک‌های ساعت اختصاصی، دو تصویر اصلی روز و شب اذان و حمایت اختیاری. [تقویم](android-companion/CALENDAR.fa.md) و [راهنمای همراه](android-companion/README.fa.md).
- نسخهٔ سورس [v1.2.21](docs/releases/v1.2.21.md) برای پیش‌انتشار آماده است؛ وضعیت تگ و دسترسی را در [Releases](https://github.com/hamerstandr/H-Suite/releases) و تغییرات را در [main](https://github.com/hamerstandr/H-Suite/tree/main) بررسی کنید. نصب‌کننده و APK آزمایشی با انتشار عمومی معتبر یکسان نیستند. [وضعیت دقیق نسخه‌ها و راهنمای نگهداری](docs/PRODUCT-STATUS.fa.md).


مجموعهٔ نرم‌افزارهای ویندوز با یک مرکز مدیریت، سرور محلی و ابزارهای همراه موبایل.

[نسخه‌ها و دریافت سورس](https://github.com/hamerstandr/H-Suite/releases) · [بسته‌های توسعه‌دهنده](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) · [آزمون‌ها و ساخت ویندوز](https://github.com/hamerstandr/H-Suite/actions/workflows/h-suite.yml)

## تغییرات ۱.۲.۱۹

رابط TrafficWatch یکپارچه شد: داشبورد، تاریخچه، پایش شناور، پنجره جزئیات، تنظیمات، نمودار و اعلان در تم روشن و تیره. ۱۰۰ رندر آزمون و آزمون‌های شروع و Toast موفق بودند؛ پایش واقعی و ثبت ترافیک نصب جدید جداگانه تأیید می‌شوند.

## تغییرات ۱.۲.۱۸

تقویم ویندوز و اندروید با هدر تاریخ سه‌گانه، ساعت عقربه‌ای و دیجیتال، تقویم ماه با نشان مناسبت و تعطیلی، برنامهٔ روز و اوقات شرعی محلی بازطراحی شد. روزهای قمری و اوقات شرعی محاسباتی با برچسب تقریبی نمایش داده می‌شوند. آزمون تقویم ویندوز ۳۲ مورد و ۴۰ رندر بصری، و تقویم و همراه Android ۱.۰.۲۱ با ۸۸ آزمون واحد موفق و ساخت Gradle بررسی شدند؛ آزمون نصب و اجرای این نسخه روی گوشی فیزیکی باقی است. ساخت APK خصوصی فقط با کلید قبلی و بدون انتشار عمومی انجام می‌شود.

برای نصب و توسعه، نسخهٔ مرکزی و نسخهٔ دقیق کتابخانه‌ها را در [Packages](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) دنبال کنید؛ نسخهٔ ۱.۲.۱۳ تاریخی است.

## تغییرات ۱.۲.۱۴

مدیر دانلود اطلاعات فایل را با دکمهٔ «بررسی لینک» از سرور می‌گیرد. در افزونهٔ ۳.۴.۰ ابتدا منوی دانلود رسمی قسمت را باز کنید و سپس «بررسی ویدیوی این زبانه» را بزنید. در پخش‌کننده با Ctrl+M میان نمای کامل و فشرده جابه‌جا شوید.

## بهبودهای مهم ۱.۲.۲۰
- وزیرمتن مشترک، تب‌ها و اسکرول‌بارهای گرد، جدول‌ها و فیلدهای فارسی خوانا؛ کنترل‌ها و تم روشن/تیره هماهنگ با H Suite.
- DownloadManagerH: قابلیت دانلود چندقسمتی، سقف اتصال و سرعت، کنترل تاریخ، فیلد عددی و رنگ، تنظیم پنجره‌های افزودن/تکمیل و دسته‌ای، سه صدای اعلان Windows و راهنمای افزونه. آزمون واقعی WPF در ۸۰ نمای مصنوعی و ۳۳ فیلد در هر تم انجام شده است.
- Android 1.0.21: تنظیمات مستقل تقویم و اذان‌گو، ویجت‌های قابل شخصی‌سازی، انتخاب شهر جست‌وجوشدنی و سفر، صفحهٔ اختصاصی هنگام هشدار و سیاست صدای Alarm؛ مرورگر و تقویم اجازهٔ عکس‌گرفتن دارند. دادهٔ محاسباتی و منبع رسمی در رابط تفکیک می‌شوند.

## بهبودهای ۱.۲.۲۱

- به‌روزرسان: تشخیص انتشار پایدار بدون نصب‌کننده، توقف دریافت در هنگام قطع یا سکون شبکه، تلاش مجدد و حفظ امضای معتبر و SHA-256.
- حمایت اختیاری توسعه در استودیو؛ کپی صریح شماره کارت بدون پرداخت یا ارسال شبکه.
- تقویم ویندوز: ابزارک شیشه‌ای قابل جابه‌جایی و سنجاق، ساعت ایران، اوقات شرعی تقریبی ۳۱ مرکز استان، اعلان و صدای محلی مجاز و قابل تنظیم (پیش‌فرض خاموش). نوای اذان همراه فایل توزیع نمی‌شود.

## دانلود و نصب

**نسخهٔ ۱.۲.۲۱** برای پیش‌انتشار سورس آماده شده است. [تغییرات ۱.۲.۲۱](docs/releases/v1.2.21.md) را ببینید. نصب‌کنندهٔ عمومی مورد اعتماد برای این نسخه هنوز تأیید نشده است. خروجی آزمایشی Actions نباید به Releases پیوست یا به‌عنوان نصب عمومی عرضه شود.

در استودیو، بخش «شخصی‌سازی و به‌روزرسانی»، گزینهٔ «بررسی به‌روزرسانی مجموعه» انتشار پایدار را بررسی می‌کند. بررسی هنگام شروع اختیاری است. دریافت و نصب به انتخاب جداگانه نیاز دارند. در استودیو و تنظیمات مدیر دانلود می‌توانید جهت پنجره را مستقل از زبان فارسی انتخاب کنید. پیش‌فرض LTR است.

### دریافت نسخهٔ آزموده‌شده برای توسعه

1. به [Releases](https://github.com/hamerstandr/H-Suite/releases) بروید و پس از انتشار تگ، نسخهٔ `v1.2.21` را انتخاب کنید. از Assets، گزینهٔ Source code (zip) را بگیرید؛ یا از Git استفاده کنید.
2. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) را از Microsoft نصب کنید. برای پایش شبکه در TrafficWatch، [Npcap رسمی](https://npcap.com/#download) لازم است؛ فقط با تأیید خودتان نصب کنید.
3. فایل ZIP را استخراج کنید. در PowerShell داخل پوشه اجرا کنید:

```powershell
dotnet build H-Suite.slnx -c Release
./HSuite/Test.ps1
dotnet run --project HSuite/Center -c Release
```

برای ساخت از Git: `git clone --branch v1.2.21 https://github.com/hamerstandr/H-Suite.git` و سپس همان مراحل. در اجرای سورس، برنامه‌های جانبی را می‌توانید جداگانه از پروژهٔ خود اجرا کنید.

### نصب نسخهٔ عمومی، هنگامی که فایل نصب امضاشده منتشر شد

از همان صفحهٔ Releases فایل `H-Suite-Setup.exe` و هش منتشرشدهٔ `SHA256.txt` را دریافت کنید. پیش از اجرا، هش و اعتبار امضای فایل را در PowerShell بررسی کنید:

```powershell
Get-FileHash .\H-Suite-Setup.exe -Algorithm SHA256
Get-AuthenticodeSignature .\H-Suite-Setup.exe | Select-Object Status,StatusMessage
```

هش باید با هش رسمی همان نسخه برابر و وضعیت امضا `Valid` باشد. اگر فایل معتبر نیست یا Windows دربارهٔ ناشر هشدار می‌دهد، نصب را متوقف کنید. گواهی آزمایشی را به Trusted Root اضافه نکنید و هشدار امنیتی را دور نزنید. پس از تأیید، برنامه‌های H Suite را ببندید و ویزارد نصب را اجرا کنید. سپس از Start → H Suite وارد مرکز شوید. نصب‌کنندهٔ کامل در صورت همراه‌داشتن APK امضاشده، امکان دریافت برنامهٔ همراه Android از مرکز را دارد. برای جفت‌سازی امن گوشی [راهنمای راه‌اندازی](HSuite/README.md) را بخوانید.

### GitHub Packages (برای توسعه‌دهندگان، نه نصب‌کنندهٔ ویندوز)

بسته‌های NuGet `hamerstandr.HSuite.Core` و `hamerstandr.HSuite.UI` با نسخهٔ `1.2.21` برای `.NET 10` روی ویندوز آماده شده‌اند. بسته‌ها پس از آزمون مصرف‌کنندهٔ مستقل و تأیید انتشار تگ در رجیستری GitHub ثبت می‌شوند؛ `1.2.13` تاریخی همچنان بدون بازنویسی است. برای پروژه WPF از نسخهٔ هماهنگ و دقیق `1.2.21` استفاده کنید. وضعیت واقعی انتشار را در [Packages](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) بررسی کنید؛ انتشار و سطح دسترسی به مجوز GitHub وابسته است. پس از نمایش بسته و مجاز بودن حساب، منبع NuGet `https://nuget.pkg.github.com/hamerstandr/index.json` را طبق [راهنمای رسمی GitHub](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry) اضافه کنید. توکن را در سورس، README یا فایل عمومی ذخیره نکنید. این دو کتابخانه جایگزین فایل Setup نیستند. نمونه: `dotnet add package hamerstandr.HSuite.UI --version 1.2.21`؛ H.Core به‌صورت وابستگی هم‌نسخه دریافت می‌شود. [مستندات بسته](HSuite/PACKAGE.md).

## مرورگر و تقویم اندروید (نسخهٔ ۱.۰.۲۲)

- مرورگر با اینترنت گوشی و بدون نیاز به رایانه کار می‌کند؛ نشانک‌ها و تاریخچهٔ محلی حتی بدون اینترنت دیده می‌شوند. بازکردن لینک‌های جدید به اینترنت نیاز دارد و ارسال دانلود به رایانه فقط با اتصال مجاز ممکن است.
- [تقویم شمسی و اوقات شرعی آفلاین](android-companion/CALENDAR.fa.md): انتخاب شهر ثابت یا سفر، رویداد/یادداشت محلی، ویجت قابل تنظیم صفحه اصلی، اوقات رسمی یا محاسبهٔ محلی و اعلان اختیاری. برای اذان کامل، فایل مجاز خود را از گوشی انتخاب کنید؛ پخش پیش‌فرض خاموش است. زمان‌های محاسبه‌شده تقریبی‌اند و جایگزین تقویم رسمی نیستند.
- ظاهر شیشه‌ای هماهنگ، حالت روشن و تیره، کنتراست و کنترل‌های قابل خواندن در صفحه‌های کوچک.
## ابزارهای جدید نسخهٔ ۱.۲.۱۱

- [مرکز دانلود، مرورگر و اشتراک اندروید](docs/ANDROID-DOWNLOAD-CENTER.fa.md): واگذاری لینک مستقیم عمومی به مدیر دانلود رایانه، نمایش صف زنده، استریم، دریافت و تفکیک حذف سابقه از انتقال فایل به سطل بازیافت.
- [اتصال مجدد گوشی مورد اعتماد](docs/TRUSTED-RECONNECT.fa.md): ثبت صریح فقط یک گوشی در شبکهٔ محلی، محدودهٔ انتخابی و لغو اعتماد. کنترل عادی و عملیات مجاز دانلود می‌توانند با تأیید گوشی انجام شوند؛ انتقال فایل به سطل بازیافت و تبادل کلیپ‌بورد همچنان تأیید رایانه می‌خواهند. اجرای H Studio و همان نشانی شبکه لازم است.
- [H.Calendar — تقویم شمسی](HSuite/Calendar/README.fa.md): رویداد و یادداشت شخصی آفلاین، مناسبت‌های منتخب رسمی ایران و شیعه برای سال‌های ۱۴۰۵/۱۴۰۶، انتقال صریح رویداد به ToDoHWork2 بدون ورود تکراری؛ دریافت خودکار مناسبت‌های سال جاری از Time.ir با کش آفلاین و منبع مشخص.

## تصاویر واقعی رابط برنامه‌ها

تصاویر جدید مربوط به **۱۰ دی ۱۴۰۵ (۳۱ دسامبر ۲۰۲۶)** هستند. از کنترل‌های واقعی WPF و برنامه‌های ساخته‌شده در حالت آزمون ایزوله با دادهٔ ساختگی گرفته شده‌اند؛ هیچ عکس ساختگی از رابط، اطلاعات حساب، فایل شخصی یا تراکنش واقعی در آن‌ها نیست. نماهای فشرده و بزرگ، تم روشن و تیره و ابزارهای جدید را می‌توانید مقایسه کنید.

[مشاهدهٔ گالری کامل ۲۹ تصویر با توضیحات و منبع آزمون](docs/screenshots/README.md) · [وضعیت نسخه‌ها](docs/PRODUCT-STATUS.fa.md)

### H Studio و ابزارهای همراه

| مرکز اصلی | راه‌اندازی و اتصال |
| --- | --- |
| ![مرکز یکپارچهٔ برنامه‌ها](docs/screenshots/center-wide.png) | ![ویزارد راه‌اندازی امن](docs/screenshots/center-wizard.png) |
| [نمای فشرده و راست‌به‌چپ](docs/screenshots/center-compact.png) | [کنترل و اشتراک رسانه، دانلود و فایل](docs/screenshots/center-remote.png) |

### DownloadManagerH

| تم تیره و جدول قابل مرتب‌سازی | تم روشن با گروه و پیشرفت |
| --- | --- |
| ![مدیر دانلود تم تیره](docs/screenshots/download-main.png) | ![مدیر دانلود تم روشن](docs/screenshots/download-light.png) |

| افزودن دانلود و بررسی لینک | تنظیمات اتصال بومی مرورگر |
| --- | --- |
| ![افزودن فایل مجاز، هش و زمان‌بندی](docs/screenshots/download-add.png) | ![اتصال Chrome، Edge و Firefox](docs/screenshots/download-browser.png) |

[دانلود گروهی](docs/screenshots/download-bulk.png) · [زمان‌بندی گروه](docs/screenshots/download-group.png) · [بررسی صحت SHA-256](docs/screenshots/download-integrity.png)

### TrafficWatch

| پایش زندهٔ نمونه | نمودار مصرف |
| --- | --- |
| ![پایش با وضعیت اینترنت](docs/screenshots/traffic-monitor.png) | ![نمودار نمونهٔ دریافت و ارسال](docs/screenshots/traffic-chart.png) |

| قطع شبکه | فقط شبکهٔ محلی |
| --- | --- |
| ![وضعیت قطع شبکه](docs/screenshots/traffic-disconnected.png) | ![وضعیت شبکهٔ محلی](docs/screenshots/traffic-local.png) |
| **فقط اینترانت** | **اینترنت** |
| ![وضعیت فقط اینترانت](docs/screenshots/traffic-intranet.png) | ![وضعیت اینترنت](docs/screenshots/traffic-internet.png) |

[مرکز کنترل برنامه‌ها](docs/screenshots/traffic-dashboard.png) · [تاریخچهٔ مصرف](docs/screenshots/traffic-history.png). وضعیت‌ها در این تصاویر سناریوهای آزمونی‌اند، نه گزارش شبکهٔ لحظه‌ای.

### Music Player H و ToDoHWork2

| پخش‌کنندهٔ موسیقی | دفتر کار و پیشرفت |
| --- | --- |
| ![پخش‌کننده با فهرست نمونه](docs/screenshots/music-wide.png) | ![دفتر کار با وظایف آزمایشی](docs/screenshots/todo-wide.png) |
| [نمای کوچک پخش‌کننده](docs/screenshots/music-compact.png) · [استودیوی صدا](docs/screenshots/music-studio.png) | [نمای فشردهٔ دفتر کار](docs/screenshots/todo-compact.png) |

### تقویم و تحلیل فضای دیسک

| H.Calendar | H.Storage |
| --- | --- |
| ![تقویم سه‌تاریخه و اوقات شرعی](docs/screenshots/calendar-wide.png) | ![نمودار حلقه‌ای تحلیل فضای دیسک با فایل‌های نمونه](docs/screenshots/storage-wide.png) |
| [تقویم فشرده](docs/screenshots/calendar-compact.png) · [برنامه روز و اوقات شرعی](docs/screenshots/calendar-prayer.png) | [نمای فشردهٔ تحلیل دیسک](docs/screenshots/storage-compact.png) |

برای Android به [مستندات همراه](android-companion/README.fa.md) مراجعه کنید؛ این گالری تصاویر Windows است و تصویر یا آزمون فیزیکی گوشی ادعا نمی‌کند.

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
