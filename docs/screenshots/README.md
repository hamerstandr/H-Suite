# گالری رابط H Suite

بازبینی ۱۰ دی ۱۴۰۵ / 2026-12-31 · [بازگشت به README مرکزی](../../README.md) · [وضعیت انتشار](../PRODUCT-STATUS.fa.md)

۲۹ تصویر از رابط‌های WPF واقعی با دادهٔ ساختگی (نه اسکرین‌شات صفحهٔ شخصی). تصاویر خروجی fixture هستند؛ رنگ پس‌زمینهٔ خنثی فقط برای نمایش شفافیت روی GitHub و اصلاح جهت خروجی آینه‌ای ToDo استفاده شده است. تصاویر نه اثبات نصب واقعی و نه اثبات اتصال گوشی هستند.

## H Studio و ابزارها

| مرکز اصلی | نمای فشرده RTL |
| --- | --- |
| ![مرکز](center-wide.png) | ![مرکز فشرده](center-compact.png) |
| **ویزارد** | **کنترل و اشتراک همراه** |
| ![راه‌اندازی](center-wizard.png) | ![اشتراک رسانه و فایل](center-remote.png) |
| **فضای دیسک** | **نمای فشردهٔ دیسک** |
| ![نمودار حلقه‌ای فایل نمونه](storage-wide.png) | ![تحلیل دیسک فشرده](storage-compact.png) |

نمونه‌های تحلیل دیسک از ۱۵ فایل ساختگی در پوشه عمومی و موقت هستند؛ مسیر حساب شخصی نمایش داده نشده است. منبع: fixture `--test-center-layout` مرکز در [1.2.19](https://github.com/hamerstandr/H-Suite/commit/efdcbbfc1f791903bdbab54c741a475f53766bb7)، پایان موفق.

## مدیر دانلود

| تیره | روشن |
| --- | --- |
| ![صف تیره](download-main.png) | ![صف روشن](download-light.png) |
| **افزودن تکی** | **افزودن گروهی** |
| ![لینک و هش](download-add.png) | ![گروه لینک‌های نمونه](download-bulk.png) |
| **اتصال استاندارد مرورگرها** | **گروه و زمان‌بندی** |
| ![اتصال مرورگر](download-browser.png) | ![مدیریت گروه](download-group.png) |

![بررسی صحت محلی فایل نمونه](download-integrity.png)

منبع: `HSuite/Tests/DownloadVisualQA` روی XAML فعلی [c3bc78c](https://github.com/hamerstandr/H-Suite/commit/c3bc78c12994cac5cf9748f0b9b67c75283a4a06)، آزمون UI و دیالوگ کامپایل‌شده از اصلاح [a90175b](https://github.com/hamerstandr/H-Suite/commit/a90175b72ebd2cab9bcd9e8b8da839e842358e93) و fixture [صحت کلیک](https://github.com/hamerstandr/H-Suite/commit/125641d9201284236656f44939cfefa37b9a1d43)، خروج موفق. URL نمونه `example.test` است، نه دانلود واقعی اینترنت.

## TrafficWatch

| پایش شبکه | کنترل H Suite از پایش |
| --- | --- |
| ![اینترنت](traffic-monitor.png) | ![مرکز کنترل](traffic-dashboard.png) |
| **نمودار دریافت/ارسال** | **تاریخچه مصرف** |
| ![نمودار](traffic-chart.png) | ![تاریخچه](traffic-history.png) |
| قطع شبکه | شبکه محلی |
| ![قطع](traffic-disconnected.png) | ![شبکه](traffic-local.png) |
| فقط اینترانت | اینترنت |
| ![اینترانت](traffic-intranet.png) | ![اینترنت](traffic-internet.png) |

منبع: ۱۳۲ رندر fixture ترکیبی در [87b3d32](https://github.com/hamerstandr/H-Suite/commit/87b3d324a750457645d20c8ad3055a9cd767a902). نشانی 192.0.2.10 و اعداد مصرف آزمایشی‌اند. این تصاویر چهار وضعیت را شبیه‌سازی می‌کنند؛ نتیجهٔ اتصال واقعی را نشان نمی‌دهند.

## Music Player H

| نمای کامل | پخش‌کنندهٔ کوچک |
| --- | --- |
| ![پخش و فهرست نمونه](music-wide.png) | ![پخش فشرده](music-compact.png) |

![اکولایزر استودیوی صدا](music-studio.png)

منبع: fixture `--test-layout` از نسخهٔ 1.2.16 شامل آخرین تغییرات UI پخش‌کننده، [69a733f](https://github.com/hamerstandr/H-Suite/commit/69a733f)؛ پایان موفق. نمونه‌ها فایل موسیقی واقعی نیستند.

## ToDoHWork2

| دفتر و پیشرفت | پنجره فشرده |
| --- | --- |
| ![دفتر آزمایشی](todo-wide.png) | ![دفتر فشرده](todo-compact.png) |

منبع: fixture `--test-layout` نسخهٔ نصب‌شدهٔ بدون تغییر UI نسبت به [c7cf60c](https://github.com/hamerstandr/H-Suite/commit/c7cf60c)؛ پایان موفق. اصلاح جهت افقی فقط برای خوانایی رندر راست‌به‌چپ.

## H.Calendar

| تقویم و اوقات شرعی | نمای فشرده |
| --- | --- |
| ![تقویم سه‌گانه](calendar-wide.png) | ![تقویم کوچک](calendar-compact.png) |

![بخش برنامهٔ روز، انتخاب شهر و اوقات شرعی](calendar-prayer.png)

منبع: fixture `--test-layout` تقویم 1.2.18 [a13f133](https://github.com/hamerstandr/H-Suite/commit/a13f13314b467dd2664009152e83c587047f0b1e)؛ پایان موفق. ساعت و تاریخ از زمان اجرای نمونه‌اند؛ رویداد ساختگی و زمان‌های شرعی تقریبی هستند.

## Android

[راهنمای Android](../../android-companion/README.fa.md) و [تقویم Android](../../android-companion/CALENDAR.fa.md). در این نوبت از گوشی فیزیکی عکس عمومی نگرفته‌ایم. هیچ رندر وب یا ماکاپی به‌عنوان عکس واقعی Android منتشر نشده است.
