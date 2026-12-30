# Startup regression tests

Run from the H-Suite root with .NET 10:

    dotnet run --project apps/TrafficWatch/tests/StartupDeadline/StartupDeadline.Tests.csproj -c Release

The test links the production startup-deadline coordinator directly. It verifies completion,
failure, timeout, cancellation, single background worker and harmless late return.
It does not enumerate interfaces, capture traffic, change Npcap, install the executable,
or claim successful startup on a particular physical computer.

On a normal launch, TrafficWatch now caps initialization at 15 seconds. If native Npcap
enumeration or opening an adapter does not return, the visible taskbar window reports the
problem and offers Exit; restart the program to try again. A blocked native call cannot be
forcibly cancelled safely; cancellation prevents subsequent device opens and UI activation.
An unusable adapter no longer discards successful adapters. If no adapter can be started,
the app fails visibly rather than displaying zero traffic as valid data.
Socket mapping polls are limited to 10 Hz with at most one in-flight snapshot.
The installed app and driver settings are unchanged by this test.

For physical acceptance, close any old TrafficWatch instance normally, launch the release,
confirm the startup window is closable, confirm real traffic appears when a valid adapter
is available, and confirm exit does not leave a process running. With the driver unavailable,
confirm the error state rather than endless loading; do not disable the system driver just
to execute this test.
Startup writes a small diagnostic to %LOCALAPPDATA%/TrafficWatch/startup-status.txt.
It contains timestamp, elapsed milliseconds, phase, final result and numeric counts or
error category; it never includes packet contents, addresses, interface names, or exception messages.
A final timeout/failure cannot be overwritten by a late worker. Npcap address/mask data now
avoids redundant Windows interface scanning in the ordinary IPv4 case; firmware/drivers
that omit usable address information fall back to the existing Windows API. Known disconnected
and loopback devices are skipped, unknown status remains eligible. No driver change or
privilege escalation is attempted.
After a Release publish, also verify the actual tray pack URI against the compiled WPF
resources. Example from H-Suite root:

    pwsh -File apps/TrafficWatch/tests/StartupDeadline/Verify-TrayResource.ps1 -ResourceFile apps/TrafficWatch/TrafficWatch/obj/Release/net10.0-windows/win-x64/TrafficWatch.g.resources

The former URI targeted loose Tray.ico, which the Release WPF resources did not contain.
The corrected URI matches the shared embedded suite icon, with a fallback system icon.
Real capture metrics continue updating when optional adapter metadata is unavailable;
the metadata snapshot uses one background operation rather than blocking the UI timer.