# DownloadManagerH offscreen WPF visual QA
Run on Windows with .NET 10 desktop SDK from the repository root:

```powershell
dotnet run --project HSuite/Tests/DownloadVisualQA -c Release -- apps/DownloadManagerH/DownloadManagerH/DownloadManager "$env:TEMP\dmh-visual-results"
```

This test loads the real theme dictionaries and layout XAML from the app. It removes window-class and event-handler attributes before parsing so it never starts the real downloader, bridge, startup registration, or accesses browser profiles. The test lays out the main, settings, single/bulk add and completion surfaces at minimum dimensions under modern and dark themes. It checks foreground contrast and label geometry, verifies disabled action contrast and renders PNGs including the scrolled settings extension section. It does NOT validate click-handler behavior, live Windows focus, native backdrop or actual persisted data; those require integrated application tests.
