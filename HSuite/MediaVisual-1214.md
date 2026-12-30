# Media UI review · 1.2.14

Baseline 0f338b88 (v1.2.13). DownloadVisualQA passed 36 states but the 760×480 RTL render reversed the transport triangle. Video, start and resume reused it. The executable, tray and custom message box referenced two legacy chevrons independently of Center. Dialog drawings used fixed dark ink. The player hard-coded dark cards, white Studio labels and a dark selected row. The existing taskbar actions already share playback commands. The player has a responsive compact layout, not a separate mini window.

Design references: H.UI Glass, Center surfaces, TrafficWatch Settings and Calendar's Segoe UI/Tahoma RTL stack.

## Verification on Windows

Built Release with .NET 10, cached packages, serial MSBuild (-m:1), separate artifacts and self-contained win-x64 output. H.Center built with one existing nullable warning. DownloadVisualQA build reported 200 warnings and zero errors. H.UI was unchanged.

- DownloadManagerH.exe --test-layout exited 0. This loads the compiled window and checks its icon, empty state, taskbar commands and Add button, with an isolated app name and no clipboard monitoring, tray registration or Center listeners.
- DownloadVisualQA passed 72 states across 15 windows in light and dark at two widths. Additional captures cover browser settings, failed and empty queues. Compiled modal clicks passed single and bulk start vs queue, select/clear, Persian digits and file integrity. VideoQA passed two tabs at two sizes in both themes.
- DownloadEngineTests passed range, fallback, unknown length, pause/resume, scheduling, simultaneous queue limits, existing-file protection, SHA-256, clipboard filters and handoff validation. VideoQA transferred a generated silent MP4 over loopback in four ranges. A repeat run against an occupied filename failed as intended. A fresh output directory passed.
- BrowserHostTests and DownloadBridgeTests passed. The installed bridge occupied 24680, so the isolated test now selects an ephemeral loopback port. Run the four HSuite/Tests/browser-*.cjs suites with Node. All three browser variants passed simulated permission, candidate, panel and explicit quality review tests.
- Official website download menus were inspected in the browser. The extension's URL selection functions fed an isolated .NET harness using FileLinkInfo and the actual DownloadManager engine. Both official 480p options returned 302 then 206. Telewebion yielded 220,538,590 bytes at 854×480. Namasha yielded 187,014,998 bytes at 854×362. FFprobe identified H.264/AAC. Local source and destination SHA-256 values matched. Media, temporary URLs and personal data are excluded from Git.
- MusicPlayerH.exe --test-layout <folder> --light and --dark passed five window widths, compact view, restore, empty state and Studio. Reviewed rendered WPF images for both applications. The six foreground/background pairs tested in the player reached at least 6.20:1 using nominal RGB. This excludes composited glass and OS chrome.
- --test-playback, --test-codecs and --test-films passed on generated fixtures. Verified FLAC/M4A/MP3/OGG/WAV, H.264 video output, Persian SRT selection and hide/restore, playlist deduplication, equalizer state, playback controls and taskbar progress. LibVLC emitted DX11 blend/thumbnail warnings during an offscreen run. A captured frame showed subtitle text.

## Limits

No extension was installed in a personal browser. The complete installed popup → native host → desktop chain and live Center commands were not driven together. No personal clipboard was read. Live clipboard changes, OS high contrast and theme transitions, DPI changes, shell thumbnail clicks, tray interaction, full keyboard navigation and installer behavior remain manual checks. The player selects the Windows app palette at startup. No release, signing, installation, main merge or tag was performed.
