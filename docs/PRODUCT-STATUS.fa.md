# وضعیت نسخه‌ها و نگهداری H Suite

تاریخ: ۱۰ دی ۱۴۰۵ / 2026-12-31. مرجع توسعه: شاخهٔ main مخزن [H-Suite](https://github.com/hamerstandr/H-Suite). این سند گزارش قابلیت‌ها و وضعیت آزمون است، نه ادعای انتشار عمومی.

| جزء | آخرین وضعیت قابل بررسی | آزمون یا محدودیت |
| --- | --- | --- |
| H Studio / H.Center | 1.2.21، به‌روزرسان با محدودیت سکون شبکه، تلاش مجدد و حمایت اختیاری | آزمون محلی ایزوله موفق؛ امضای عمومی معتبر هنوز تأیید نشده |
| DownloadManagerH | جدول، فرم‌ها، تنظیمات دانلود و صدای پایان، دریافت چندقسمتی و اتصال بومی | [۸۰ نمای WPF، ۳۳ فیلد در هر تم](https://github.com/hamerstandr/H-Suite/actions/runs/52948098996)؛ [آزمون موتور و افزونه](https://github.com/hamerstandr/H-Suite/actions/runs/52948095387) |
| TrafficWatch | چهار سطح اتصال، تم هماهنگ و اعلان‌های کنترل‌شده | [کامیت](https://github.com/hamerstandr/H-Suite/commit/87b3d324a750457645d20c8ad3055a9cd767a902)؛ ۳۶ آزمون، ۱۳۲ رندر، اتصال اینترنت واقعی |
| Music Player H | نمای کامل/فشرده، پخش محلی، استریم مجاز گوشی | اتصال و پخش فیزیکی با گوشی نیازمند آزمون دستگاه |
| ToDoHWork2 | دفترهای محلی، ورود رویداد تقویم با تأیید و شناسهٔ ثابت | همگام‌سازی ابری ادعا نمی‌شود |
| H.Calendar | تقویم سه‌تاریخه، ابزارک شیشه‌ای، اوقات شرعی ۳۱ شهر، اعلان و صدای اذان اختیاری | ۵۴ آزمون در CI نامزد؛ اوقات محاسباتی تقریبی؛ صدای واقعی و چند نمایشگر هنوز آزموده نشده |
| Android Companion | 1.0.25 / code 26؛ حفظ نشست با برگشت و بررسی زندهٔ ارتباط؛ تم تیره/روشن، مرورگر، تقویم و ابزارک | ۹۸ آزمون واحد موفق؛ CI اندروید موفق؛ سه چرخه Back و ابزارک روی A53 با ۱.۰.۲۴ آزموده شد؛ تکرار آزمون فیزیکی سربرگ ۱.۰.۲۵ باقی است |
| H.Core / H.UI | NuGet 1.2.21 نامزد انتشار | بستهٔ توسعه، نه نصب‌کننده؛ آزمون مصرف‌کنندهٔ مستقل و انتشار رجیستری طبق گردش کار تگ |

## دانلود و ساخت
- [Releases مرکزی](https://github.com/hamerstandr/H-Suite/releases)؛ [یادداشت نسخهٔ 1.2.21](releases/v1.2.21.md)؛ وضعیت تگ و پیش‌انتشار در Releases. تغییرات main به معنی انتشار اجرایی تازه نیستند.
- [Packages مرکزی](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) و [CI ویندوز](https://github.com/hamerstandr/H-Suite/actions/workflows/h-suite.yml). [آخرین آزمون چهار وضعیت اتصال](https://github.com/hamerstandr/H-Suite/actions/runs/52912061447).
- برای ساخت، Windows و .NET 10 SDK نیاز است؛ Android با SDK 36 و Gradle پروژه ساخته می‌شود. برای نصب عمومی فقط فایل با هش رسمی و Authenticode معتبر را اجرا کنید.
- مسیر دریافت APK در H Studio هش را بررسی می‌کند. وجود فایل در نصب‌کنندهٔ کامل فقط پس از بسته‌بندی APK امضاشده معتبر است. APK QA خصوصی فقط پس از آزمون و امضای کلید توسعه‌دهنده به لپ‌تاپ اضافه می‌شود؛ دستگاه واقعی هنوز تأیید نشده.

## پروژه‌های مستقل
نسخه‌های تاریخی مستقل و بسته‌های توسعه را با شاخهٔ یکپارچه اشتباه نگیرید.
| پروژه | سورس یکپارچه | انتشار مستقل | بستهٔ مستقل |
| --- | --- | --- | --- |
| [TrafficWatch](https://github.com/hamerstandr/TrafficWatch) | [ماژول](../apps/TrafficWatch/) | [Releases](https://github.com/hamerstandr/TrafficWatch/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=TrafficWatch) |
| [DownloadManagerH](https://github.com/hamerstandr/DownloadManagerH) | [ماژول](../apps/DownloadManagerH/) | [Releases](https://github.com/hamerstandr/DownloadManagerH/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=DownloadManagerH) |
| [Music Player H](https://github.com/hamerstandr/music-player-H) | [ماژول](../apps/music-player-H/) | [Releases](https://github.com/hamerstandr/music-player-H/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=music-player-H) |
| [ToDoHWork2](https://github.com/hamerstandr/ToDoHWork2) | [ماژول](../apps/ToDoHWork2/) | [Releases](https://github.com/hamerstandr/ToDoHWork2/releases) | [Packages](https://github.com/users/hamerstandr/packages?repo_name=ToDoHWork2) |

## قراردادهای امنیت و انتشار
- یک سورس افزونه؛ خروجی‌های مرورگر جدا در زمان انتشار ساخته می‌شوند. واگذاری دانلود فقط با رضایت کاربر و پذیرش پایدار همان نشانی. مرورگر تاریخچه یا فایل‌های کامل را حذف نمی‌کند.
- فقط لینک مستقیم عمومی/مجاز؛ فایل‌های محافظت‌شده یا محتوای سرویس بدون گزینهٔ دانلود مجاز استخراج نمی‌شوند.
- داده‌ها و اتصال گوشی با اجازهٔ مشخص، امکان لغو اعتماد و محدودیت دسترسی. محتوای تقویم، یادداشت و کلیپ‌بورد بدون تأیید منتقل نمی‌شود.
- پیش از هر انتشار اجرایی، ساخت و آزمون شاخهٔ دقیق، هش، امضا، آزمون نصب و در صورت نیاز تست گوشی را ثبت کنید. پیش‌انتشار سورس 1.2.21 نباید نصب‌کنندهٔ QA، گواهی خودامضا، کلید خصوصی یا APK امضانشده را به Releases پیوست کند. برچسب‌های نسخه و بسته‌های موجود را بازنویسی نکنید.

## شواهد نامزد 1.2.20
- [CI یکپارچهٔ ویندوز و Android روی سورس قبل از تغییر شماره نسخه](https://github.com/hamerstandr/H-Suite/actions/runs/52950748222) موفق بود.
- [CI مستقل مدیر دانلود](https://github.com/hamerstandr/DownloadManagerH/actions/runs/52949288358): دانلود چهارقسمتی در آزمون کنترل‌شده 4.17× سریع‌تر از تک‌قسمت، نه تضمین سرعت شبکهٔ واقعی؛ SHA-256 و سقف اتصال بررسی شدند.
- [رندرهای مستقل مدیر دانلود](https://github.com/hamerstandr/DownloadManagerH/actions/runs/52949292853): ۸۰ وضعیت موفق؛ فونت وزیرمتن بسته‌بندی‌شده و ۳۳ فیلد در هر تم.

## شواهد نامزد 1.2.21
- [به‌روزرسان و آزمون‌های یکپارچه نامزد](https://github.com/hamerstandr/H-Suite/actions/runs/52966367107)؛ تست WPF روی لپ‌تاپ هم موفق است. ارتباط واقعی GitHub API از لپ‌تاپ در زمان آزمون با خطای DNS مواجه شد.
- [تقویم، ۵۴ آزمون نامزد](https://github.com/hamerstandr/H-Suite/actions/runs/52967571405)؛ آزمون اعلان صوتی فیزیکی و چند نمایشگر باقی است.
- [تم، مرورگر و ویجت Android نامزد](https://github.com/hamerstandr/H-Suite/actions/runs/52967033060)؛ ۹۱ آزمون محلی بدون شکست، تصویرهای اصلی WebP در شاخهٔ یکپارچه آزموده می‌شوند.
