# H Suite Android companion

## Current integrated build

Android 1.0.25 (versionCode 26) is the integrated source candidate. It retains the independently launchable offline Persian calendar, native widget management, offline Solar Hijri/Gregorian/computed lunar date converter, prayer settings with fixed/travel location and local alarm handling, and browser independent of PC pairing. The browser has compact native icon-only controls with localized tooltips, screen-reader labels and 48dp touch targets. Light/dark appearance is persisted across the main app, calendar and theme-matched widgets. Two responsive original digital clock faces and two palettes expand the existing per-widget controls; the prayer header uses original day/night WebP artwork. Settings include an optional developer support card with explicit local copy only, no purchase or network transfer. Bookmarks/history work offline; opening new web pages requires a network. The integrated companion passed 98 unit tests and CI debug/release builds. Back from the dashboard backgrounds the task without discarding the live session; an authenticated status check detects connection loss. Remote mode exposes bounded suite presence. Galaxy A53 acceptance on 1.0.24 covered three connected Back/reopen cycles, desktop disconnect detection, and saved lock-screen widget style. The 1.0.25 header consistency patch passed automated tests; the full physical reconnection scenario was not repeated. Signed public-store release and physical device acceptance are not claimed. See [calendar](CALENDAR.fa.md), [artwork provenance](ARTWORK.fa.md) and [product status](../docs/PRODUCT-STATUS.fa.md).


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

### Widget appearance (1.0.30)
Tap the current clock style to open a dedicated appearance screen with live preview, 16 faces, Persian/Arabic/English numeral selection, independent 12/24-hour formats, prayer display style and four background opacity levels. Saving changes only the selected widget.

Galaxy A53 / One UI device QA: explicit numeral choices render in the picker, while the live launcher clock can still render device-locale numerals (English in particular). 1.0.31 pins language hints and distinct stable clock identities; the device limitation remains observed. The native live clock and other settings remain functional.

### Independent clock formatting (1.0.32)
The app formats explicit Persian, Arabic or English numerals and 12-hour markers (ق.ظ/ب.ظ, ص/م, am/pm) independently of the launcher. It rasterizes only the clock face with accessible text; one shared non-wakeup RTC minute alarm runs for independent/12-hour clocks when existing exact-alarm access is available. Without access, use a native live-clock fallback. Prayer alarms and system language are unchanged.

Physical Galaxy A53 / One UI acceptance: English, Arabic and Persian 12-hour clock faces and English 24-hour face visibly verified on the actual home widget. Minute refresh observed; restoring the native default also passed. 103 unit tests, lint and release build passed.

### Prayer widget frames (1.0.33)
Choose plain, one shared border, or six individual prayer cells with the upcoming prayer emphasized. Clock/opacity and time/name order remain separate settings. The Today button refreshes just that widget locally, without launching the calendar or sending an adhan notification. All three styles and Today action verified on Galaxy A53 / One UI; 104 unit tests passed.

### Efficient minute refresh (1.0.34)
One shared non-wakeup RTC minute alarm refreshes clock/prayer widgets with existing exact-alarm access; otherwise Android uses an inexact fallback. Native clocks tick in the host, while only dynamic prayer content/next-refresh status is patched in place. Independent raster clocks rebuild only as required. The per-second countdown is replaced by the next refresh time (also tappable). Full prayer grids omit the redundant next-prayer summary; next-only mode retains it. No additional network activity or prayer notification is introduced.

Physical 1.0.34 acceptance: clock 21:58→21:59 and next refresh 21:59→22:00; full-grid summary hidden, next-only summary retained, and tapping refresh stayed on the launcher. 105 unit tests, lint and release build passed.

### Widget 1.0.35
Removed Today; remaining time to the next prayer is displayed in hours and minutes, without seconds. Tap to refresh locally. The shared non-wakeup minute timer and next-only display remain unchanged.


### Browser 1.0.36

- Native Chrome-inspired tab overview, per-tab controls and preserved browsing state.
- Gallery and clipboard shortcuts from Media Control & Share retain existing permission and consent gates.
- Explicit public file links, user-initiated popup handling and actionable PC download errors; no transfer of browser credentials or protected manifests.
