# Video download QA

The new toolbar command is **ویدیو و یوتیوب**. It offers the official YouTube Studio export for your own uploads, the Google Takeout bulk archive, and a direct-video queue. YouTube Studio exports video in 360p or 720p according to the source; it may require sign-in and only supports eligible videos. Other users' videos are subject to YouTube's official download options. The program does not extract streams, bypass access controls, or import browser credentials. See [YouTube Help](https://support.google.com/youtube/answer/56100/) and [YouTube Terms](https://www.youtube.com/t/terms). Official exports run inside the user's browser; if an eligible direct download is exposed to the already-enabled browser extension, the normal handoff workflow applies. Authenticated downloads remain in the browser.

The direct-video route requires the user to confirm downloading rights, a public HTTPS URL with a recognized video extension (HTTP loopback for local fixtures), a matching file extension and video MIME, and an existing destination folder. It rejects YouTube player/CDN URLs, queries, credentials, streaming manifests, invalid file names, and redirects. A persisted `AuthorizedDirectVideo` flag guards the existing download engine's probe and each transfer part, without changing ordinary downloads or forwarding cookies. The manager handles pause/resume, supported HTTP range transfers, global speed limit and progress. The dialog's start action uses the same queue and detail view as other downloads.

## Reproduction

Build the Windows QA harness from the repository root with the .NET 10 SDK:

```powershell
dotnet publish HSuite/Tests/VideoQA/VideoQA.csproj -c Release -r win-x64 --self-contained true -o C:/QA/video/bin
ffmpeg -f lavfi -i color=c=0x1B6C7B:s=320x180:r=24 -t 0.5 -an -c:v libx264 -pix_fmt yuv420p C:/QA/video/source.mp4
C:/QA/video/bin/VideoQA.exe visual C:/QA/video/source.mp4 C:/QA/video/visual
C:/QA/video/bin/VideoQA.exe engine C:/QA/video/source.mp4 C:/QA/video/engine
```

Use a new empty QA output directory. The harness checks the compiled WPF dialog in two themes and two sizes, validates inputs, runs an actual local range transfer of a generated silent video, compares bytes with SHA-256, verifies the persisted queue guard, and confirms that invalid responses and redirects do not produce completed files. It does not activate Chrome, access a YouTube account, open the official links, or test real remote YouTube exports.