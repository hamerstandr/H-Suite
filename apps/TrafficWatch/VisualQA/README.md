# TrafficWatch visual acceptance

Run from the H-Suite root with .NET 10 on Windows:

    dotnet run --project apps/TrafficWatch/VisualQA/TrafficVisualQA.csproj -c Release -- VisualProof

The harness loads actual WPF resources and windows, measuring and rendering 8 floating
monitor configurations (264/292 px widths, compact/expanded, chart on/off) and 12
existing dashboard/process surfaces (420×360 and 640×480). The floating preview
constructor uses synthetic values only: no tray icon registration, packet capture,
registry write, server, or real addresses. Do not publish private traffic screenshots.

The floating monitor has explicit heights for each state rather than cumulative
height arithmetic, visible settings and expand/collapse, independent send/receive
metrics, keyboard focus, graph labels and a shared high-contrast-capable glass surface.
The settings page labels cumulative system-interface bytes separately from live speed;
metadata retrieval is asynchronous and unavailable values are not represented as zero.
Secondary settings and process windows use native resizing. A physical acceptance test
should verify compact/full, chart on/off, tray commands, settings and live update after
the previous instance has closed normally.