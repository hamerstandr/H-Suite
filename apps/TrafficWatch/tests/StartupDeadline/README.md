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