# H Suite Android companion

## راهنمای سه‌گامی

۱. در H Center ابزار موردنظر را باز و «جفت‌سازی امن اندروید» را روشن کنید. در Android یکی از روش‌های یافتن خودکار رایانه، اسکن QR با دوربین، یا ورود دستی IP/پورت/اثرانگشت/کد یک‌بارمصرف را انتخاب کنید. ورود با کد متنی نیز در همان صفحه در دسترس است.
۲. نشانی رایانه را در گوشی بررسی و تأیید کنید و سپس درخواست اتصال را روی رایانه تأیید کنید. یافتن خودکار صرفاً نشانی دستگاه را کشف می‌کند و جایگزین تأیید رمزنگاری‌شده نیست.
۳. ابزار انتخاب‌شدهٔ رایانه در گوشی باز می‌شود. در انتقال فایل، فایل ارسالی را خودتان انتخاب و تأیید کنید؛ فایل‌های دریافتی فقط از فهرست موارد مجاز جلسه قابل انتخاب هستند. در H.Remote، کنترل پخش رایانه و پخش روی گوشی بخش‌های جداگانه‌اند.

## Streaming contract

The native companion only starts playback when the remote-mode pair response contains audio=true. The approved audioName is display-only, not a path or URL. Audio uses GET /audio over the same certificate-pinned HTTPS origin and the authenticated in-memory h_remote cookie. The client requests and validates HTTP 206, exact Content-Range and Content-Length, allowed audio MIME, constant total size, a 128 KiB chunk and a 256 MiB maximum file. Redirects, alternate hosts, public IPs, malformed ranges and mismatched certificates are not accepted.

Android MediaPlayer reads the approved audio through a seekable MediaDataSource, with at most one bounded in-memory chunk cached; no full audio download is saved. The user manually starts playback; it is independent of the desktop playhead. Stop, disconnect, leaving the app, and destruction release the player and interrupt ongoing network reads. Control commands remain paired HTTPS requests to the desktop. No additional storage or microphone permission is requested.

Native QR uses the bundled, original upstream ZXing Core 3.5.3 (Apache 2.0; provenance and notice in assets/third-party). UI line icons are drawn locally by the app. No SHAREit/ShareMe assets are used.

## QA

Run the offline Gradle compile, JUnit release tests, and Lint. AudioRangeTest covers valid, truncated final, malformed, mismatched and oversized ranges; prior tests cover pairing and QR decoding. Actual phone/Windows streaming and file transfer additionally require a live paired session and trusted local connection; synthetic tests alone do not certify device playback.## Companion visual refresh

Native and browser interfaces share the H Suite dark teal/indigo palette, restrained glass cards, consistent icon-and-label controls, compact layout, and status surfaces. Native pairing and download rows use local vector badges, compatibility mode remains available, and 48dp touch targets are preserved. Browser modes use visible Farsi mode names, separate media/download control groups and original stroke icons. The browser test `HSuite/Tests/companion-visual.cjs` uses Edge/Playwright synthetic routes only (set `PLAYWRIGHT_MODULE`, `BROWSER_EXE`, and optionally `QA_SCREENSHOTS`). It verifies five modes at 320, 393 and 768 CSS pixels and unchanged control endpoints; it does not certify physical Android rendering or live transfers.
