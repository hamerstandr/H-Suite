# H Suite · TrafficWatch

## Current integrated UI screenshots

| Network monitor | Traffic history |
| --- | --- |
| ![Internet status test fixture](../../docs/screenshots/traffic-monitor.png) | ![Sample traffic graph](../../docs/screenshots/traffic-chart.png) |

[Four connection states and current gallery](../../docs/screenshots/README.md#trafficwatch). Synthetic QA values, not a measurement of a live network.


## Integrated H Suite main

The unified Windows UI now displays disconnected, local network only, Iranian intranet only, and Internet in its dashboard and floating monitor. HTTPS reachability probes are an approximation, not a guarantee of every destination. Periodic checks do not create extra toast notifications. See [current product status](../../docs/PRODUCT-STATUS.fa.md) and [Persian usage](README.fa.md).


[راهنمای فارسی نصب، کنترل، پخش روی گوشی و به‌روزرسانی](HSuite/README.md) · [Windows installer builds](https://github.com/hamerstandr/H-Suite/actions/workflows/h-suite.yml)

Version 1.1 adds H.Drop, H.Gallery, H.Clipboard, H.Remote and H.Storage. See [pairing and signing](HSuite/README.md) for private HTTPS setup, transfer limits and the test certificate.

H.Center launches the four desktop applications plus H.Focus and H.Notes. Settings open on the live IPv4 traffic table with searchable application/PID, per-direction rates and measured session bytes. Rows without fresh socket/creation-time identity are read-only. H Suite is the last tab and preserves music, resumable-download and glass-palette controls. Enable Local companion status only if you trust other processes on your Windows account.

Windows network usage monitor with a WPF desktop interface. Closing a selected process is strictly local: graceful close first; forced end requires a separate confirmation showing name/PID and risk of unsaved data. The same validated handle is used for the single target; system, services, security/capture infrastructure, elevated, other-account, unknown and background-only processes are denied. No remote command or automatic escalation is added.

[راهنمای فارسی](README.fa.md) · [Changelog](CHANGELOG.md)

## Companion apps

| Application | Local status |
| --- | --- |
| [Music Player H](https://github.com/hamerstandr/music-player-H) | Playback position (%) |
| [DownloadManagerH](https://github.com/hamerstandr/DownloadManagerH) | Total download list size |
| [ToDoHWork2](https://github.com/hamerstandr/ToDoHWork2) | Open notebook count |

Build the latest sources and run the apps as the same Windows user. In **Settings → Dashboard Server**, check **Local companion status**. Look below the switch or hover over the monitor. Samples refresh every five seconds and expire after 16 seconds. Uncheck to stop sharing. Windows CI checks the libraries. End-to-end testing with a physical adapter and phone is pending.

Sharing defaults to off. The switch stores a DWORD in `HKCU\Software\TrafficWatch\CompanionStatus`. The current-user pipe `TrafficWatchPluginPipe` accepts a newline-delimited JSON request such as `{"method":"status","parameters":{"id":"music-player","value":42}}`. Only the app ID and number are reported. This does not authenticate individual processes within the same account. Do not rely on these values for access control. The separate DownloadManagerH plugin channel is now `DownloadManagerHPluginPipe`. Update external clients accordingly.

## What it does

- Displays live upload and download speeds, process-level network activity, and historical usage totals.
- Provides a system tray menu and a built-in web dashboard for viewing statistics in a browser.
- Includes separate Windows virtual-desktop helper projects and documentation for optional dashboard integrations.

## Build and run

The current [desktop project](TrafficWatch/TrafficWatch.csproj) and [WPF virtual-desktop project](VirtualDesktop.WPF/VirtualDesktop.WPF.csproj) target `net10.0-windows`. Use Windows and the .NET 10 SDK for a source build; the Persian guide contains older build prerequisites.

```powershell
dotnet build .\TrafficWatch\TrafficWatch.csproj -c Release
dotnet run --project .\TrafficWatch\TrafficWatch.csproj
```

Open [TrafficWatch.sln](TrafficWatch.sln) in Visual Studio to inspect the full solution. Packet capture uses SharpPcap and PacketDotNet. A compatible capture driver, an active adapter and access to that adapter are necessary for capture. If speeds stay at zero, check the selected adapter and driver permissions before changing application settings.

After launch, open the dashboard from the desktop app. The web listener now binds only to 127.0.0.1. Previous LAN URLs no longer work.

## Repository map

| Path | Role |
|---|---|
| [TrafficWatch/](TrafficWatch/) | Main desktop app, capture services and dashboard assets |
| [HttpServer/](HttpServer/) | HTTP server library |
| [ServerTrafice/](ServerTrafice/) | Separate service project |
| [VirtualDesktop/](VirtualDesktop/) and [VirtualDesktop.WPF/](VirtualDesktop.WPF/) | Virtual desktop helpers |
| [Dashboard add-on development guide](DASHBOARD_ADDON_DEVELOPMENT_GUIDE.md) | Dashboard extensions |
| [Download Manager integration](TRAFFICWATCH_DOWNLOADMENGER_INTEGRATION.md) | Optional integration |

Third-party libraries are subject to their own licenses. For a bug report, include the Windows version, capture driver and steps to reproduce, but omit personal traffic data and packet captures.

## Checking startup behavior

Startup is configured per Windows user. [Program.cs](TrafficWatch/Program.cs) handles the `StartUp` preference under `HKCU\SOFTWARE\TrafficWatch` and the sign-in entry under `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run`. If the setting appears to be ignored, check Startup Apps under the same Windows account and compare the executable path with the build you launched.


### Connection status
The compact and expanded monitors show disconnected, local network only, Iranian intranet only, or Internet connected. A background HTTPS HEAD check uses IRNIC/Aparat and gstatic/Microsoft, four-second timeouts, 30-second polling and coalesced interface-change refresh. No cookies, credentials, redirects or response bodies are used. Probe reachability is an estimate, not a guarantee of access to every website. The existing capture-driver failure is preserved while a truly disconnected machine can start the monitor.

The floating monitor keeps a genuinely transparent DPI-aware perimeter and readable glass cards. The live process table uses recycled rows and refreshes only while visible and active; unchanged data is not rebound. Select a row for the compact action strip or right-click for its taskbar-like menu; monitoring settings remain internal, and closing still requires the verified current local identity and explicit confirmation.
