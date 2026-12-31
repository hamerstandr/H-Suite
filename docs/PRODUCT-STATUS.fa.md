# وضعیت نسخه‌ها و نگهداری H Suite

تاریخ: ۱۰ دی ۱۴۰۵ / 2026-12-31. مرجع توسعه: شاخهٔ main مخزن [H-Suite](https://github.com/hamerstandr/H-Suite). این سند گزارش قابلیت‌ها و وضعیت آزمون است، نه ادعای انتشار عمومی.

| جزء | آخرین وضعیت قابل بررسی | آزمون یا محدودیت |
| --- | --- | --- |
| H Studio / H.Center | 1.2.19، بررسی انتشار پایدار GitHub و اعتبارسنجی امضا | فایل QA امضای معتبر عمومی ندارد؛ نصب عمومی هنوز تأیید نشده |
| DownloadManagerH | 2.1.0، افزونهٔ 3.4.0، مرتب‌سازی جدول و اتصال بومی | [اصلاح جدول](https://github.com/hamerstandr/H-Suite/commit/a90175b72ebd2cab9bcd9e8b8da839e842358e93)، [آزمون کلیک عنوان ستون](https://github.com/hamerstandr/H-Suite/commit/125641d9201284236656f44939cfefa37b9a1d43) |
| TrafficWatch | چهار سطح اتصال، تم هماهنگ و اعلان‌های کنترل‌شده | [کامیت](https://github.com/hamerstandr/H-Suite/commit/87b3d324a750457645d20c8ad3055a9cd767a902)؛ ۳۶ آزمون، ۱۳۲ رندر، اتصال اینترنت واقعی |
| Music Player H | نمای کامل/فشرده، پخش محلی، استریم مجاز گوشی | اتصال و پخش فیزیکی با گوشی نیازمند آزمون دستگاه |
| ToDoHWork2 | دفترهای محلی، ورود رویداد تقویم با تأیید و شناسهٔ ثابت | همگام‌سازی ابری ادعا نمی‌شود |
| H.Calendar | داشبورد ویندوز شیشه‌ای، تقویم سه‌تاریخه و اوقات شرعی | ۳۲ آزمون، ۴۰ رندر؛ اوقات محاسباتی تقریبی |
| Android Companion | 1.0.14 / code 15؛ مرورگر مستقل و تقویم آفلاین | ۶۲ آزمون، Gradle release و Lint؛ آزمون فیزیکی گوشی باقی است |
| H.Core / H.UI | NuGet 1.2.13 | نسخهٔ کتابخانه مستقل از نسخهٔ نصب‌کننده است |

## دانلود و ساخت
- [Releases مرکزی](https://github.com/hamerstandr/H-Suite/releases)؛ آخرین تگ سورس [v1.2.19](https://github.com/hamerstandr/H-Suite/releases/tag/v1.2.19). تغییرات بعدی روی main به معنی انتشار اجرایی تازه نیستند.
- [Packages مرکزی](https://github.com/users/hamerstandr/packages?repo_name=H-Suite) و [CI ویندوز](https://github.com/hamerstandr/H-Suite/actions/workflows/h-suite.yml). [آخرین آزمون چهار وضعیت اتصال](https://github.com/hamerstandr/H-Suite/actions/runs/52912061447).
- برای ساخت، Windows و .NET 10 SDK نیاز است؛ Android با SDK 36 و Gradle پروژه ساخته می‌شود. برای نصب عمومی فقط فایل با هش رسمی و Authenticode معتبر را اجرا کنید.
- APK موجود در H Studio از مسیر دریافت برنامهٔ همراه با هش بررسی می‌شود. این نسخه تنها QA خصوصی است؛ دستگاه واقعی هنوز تأیید نشده.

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
- پیش از هر انتشار اجرایی، ساخت و آزمون شاخهٔ دقیق، هش، امضا، آزمون نصب و در صورت نیاز تست گوشی را ثبت کنید. برچسب‌های نسخه و بسته‌های موجود را بازنویسی نکنید.
