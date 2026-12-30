# DownloadManagerH browser connector 3.4.0

One maintained source in `apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions/Chrome`, plus the Firefox manifest. The self-contained build generates Chrome, Edge and Firefox variants with stable installed paths. `HSuite/Test-DownloadBundle.ps1` rejects missing, stale, or duplicate files. No legacy ZIP/IDM connector is distributed. The installer does not modify browser profiles.

Native Messaging host `ir.hamed.downloadmanager` is the recommended explicitly registered connection. The authenticated loopback bridge at 127.0.0.1:24680 is a separate manual fallback, never an automatic fallback. Handoff only cancels the same public transfer if the desktop durably accepts it and the user has explicitly enabled confirmed handoff. No cookie forwarding, incognito or broad host permission. Never disable browser security or install another add-on automatically. See the Persian guide in `apps/DownloadManagerH/docs/EXTENSIONS_GUIDE.md`.
