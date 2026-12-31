# H Suite Android companion

## Current integrated build

Android 1.0.21 (versionCode 22) contains the independently launchable offline Persian calendar, settings-only native widget management, offline Solar Hijri/Gregorian/computed lunar date converter with day difference and jump-to-calendar, separate prayer settings, fixed/travel city selection and dedicated optional local prayer alerts, and a browser independent of PC pairing. Bookmark/history access works offline; new web pages need a network. The locally signed QA APK is not a public-store release. 88 unit tests and Gradle release/lint passed (0 lint errors, 84 warnings); the locally signed QA APK is v2/v3 verified using its existing private signing lineage. Phone installation, widgets and background delivery remain separate physical checks. See [calendar](CALENDAR.fa.md) and [product status](../docs/PRODUCT-STATUS.fa.md).


## راهنمای سه‌گامی

۱. هر دو دستگاه را به یک شبکهٔ مطمئن وصل کنید و در ابزار دلخواه H Center «جفت‌سازی امن اندروید» را بزنید.
۲. در گوشی «یافتن رایانه‌های نزدیک» را بزنید و رایانه را انتخاب کنید. اگر هر سه بخش نشان اتصال روی دو دستگاه یکسان است، در رایانه تأیید کنید. در صورت تفاوت، درخواست را رد کنید و نشست تازه‌ای بسازید. اسکن QR و ورود دستی در گزینه‌های پیشرفته در دسترس‌اند.
۳. ابزار انتخاب‌شدهٔ رایانه در گوشی باز می‌شود. در انتقال فایل، فایل ارسالی را خودتان انتخاب و تأیید کنید؛ فایل‌های دریافتی فقط از فهرست موارد مجاز جلسه قابل انتخاب هستند. در H.Remote، کنترل پخش رایانه و پخش روی گوشی بخش‌های جداگانه‌اند.

## Streaming contract

The native companion only starts playback when the remote-mode pair response contains audio=true. The approved audioName is display-only, not a path or URL. Audio uses GET /audio over the same certificate-pinned HTTPS origin and the authenticated in-memory h_remote cookie. The client requests and validates HTTP 206, exact Content-Range and Content-Length, allowed audio MIME, constant total size, a 128 KiB chunk and a 256 MiB maximum file. Redirects, alternate hosts, public IPs, malformed ranges and mismatched certificates are not accepted.

Android MediaPlayer reads the approved audio through a seekable MediaDataSource, with at most one bounded in-memory chunk cached; no full audio download is saved. The user manually starts playback; it is independent of the desktop playhead. Stop, disconnect, leaving the app, and destruction release the player and interrupt ongoing network reads. Control commands remain paired HTTPS requests to the desktop. No additional storage or microphone permission is requested.

Native QR uses the bundled, original upstream ZXing Core 3.5.3 (Apache 2.0; provenance and notice in assets/third-party). UI line icons are drawn locally by the app. No SHAREit/ShareMe assets are used.

## QA

Run the offline Gradle compile, JUnit release tests, and Lint. AudioRangeTest covers valid, truncated final, malformed, mismatched and oversized ranges; prior tests cover pairing and QR decoding. Actual phone/Windows streaming and file transfer additionally require a live paired session and trusted local connection; synthetic tests alone do not certify device playback.## Companion visual refresh

Native and browser interfaces share the H Suite dark teal/indigo palette, restrained glass cards, consistent icon-and-label controls, compact layout, and status surfaces. Native pairing and download rows use local vector badges, compatibility mode remains available, and 48dp touch targets are preserved. Browser modes use visible Farsi mode names, separate media/download control groups and original stroke icons. The browser test `HSuite/Tests/companion-visual.cjs` uses Edge/Playwright synthetic routes only (set `PLAYWRIGHT_MODULE`, `BROWSER_EXE`, and optionally `QA_SCREENSHOTS`). It verifies five modes at 320, 393 and 768 CSS pixels and unchanged control endpoints; it does not certify physical Android rendering or live transfers.
