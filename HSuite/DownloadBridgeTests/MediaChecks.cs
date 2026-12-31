using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DownloadManagerH.Models;
using DownloadManagerH.Windows.Dialog;
using HSuite.BrowserHost;

internal static class MediaChecks
{
    static void Check(bool result, string name)
    {
        if (!result) throw new Exception(name);
    }

    public static async Task Run()
    {
        var resources = Application.Current.Resources;
        foreach (var name in new[] { "ModernTheme", "ColorfulIcons", "DownloadGlass", "ModernThemeEnhanced" })
            resources.MergedDictionaries.Add(new ResourceDictionary
                { Source = new Uri($"pack://application:,,,/DownloadManagerH;component/res/{name}.xaml") });

        // Never ask Windows for text, never save a bridge key.
        Settings.DefaultDownloadPath = @"C:\QA\Downloads";
        var key = Settings.PluginApiToken;
        Settings.PluginApiToken = "";
        foreach (bool enabled in new[] { true, false })
        {
            Settings.MonitorClipboard = enabled;
            Settings.RightToLeftLayout=enabled;
            Settings.Save();
            Settings.RightToLeftLayout=!enabled;
            Settings.MonitorClipboard = !enabled;
            Settings.Load();
            Check(Settings.GetFlowDirection()==(enabled?System.Windows.FlowDirection.RightToLeft:System.Windows.FlowDirection.LeftToRight),"direction persistence");
            Check(Settings.MonitorClipboard == enabled, "clipboard setting persistence");
            Settings.PluginApiToken = "";
        }
        var path = Path.Combine(Settings.DataDirectory,"settings.json");
        var original = File.ReadAllText(path);
        using (var saved = JsonDocument.Parse(original))
            Check(saved.RootElement.GetProperty("PluginApiToken").GetString()=="","saved an API key");
        File.WriteAllText(path, """{"MonitorClipboard":false,"EnableClipboardMonitoring":true}""");
        Settings.Load();
        Check(!Settings.MonitorClipboard,"legacy key overrode opt-out");
        File.WriteAllText(path, """{"EnableClipboardMonitoring":true}""");
        Settings.Load();
        Check(Settings.MonitorClipboard,"legacy opt-in ignored");
        File.WriteAllText(path,original);
        Settings.Load();
        Settings.PluginApiToken = key;
        Directory.SetCurrentDirectory(Settings.DataDirectory);
        ClipboardChecks();
        await MetadataChecks();
        await LocalRedirect();
        VisualChecks();
    }

    static void VisualChecks()
    {
        var output = Environment.GetEnvironmentVariable("HSUITE_QA_IMAGES");
        if (string.IsNullOrEmpty(output)) return;
        Directory.CreateDirectory(output);
        var contrast = new ResourceDictionary();
        Application.Current.Resources.MergedDictionaries.Add(contrast);
        try
        {
            DownloadManager.Models.ThemeManager.ApplyContrast(contrast, System.Windows.Media.Brushes.Black, System.Windows.Media.Brushes.White);
            var dialog = new InputDialog(false) { Width=490, Height=460, ShowInTaskbar=false, ShowActivated=false, Opacity=0 };
            ((TextBox)dialog.FindName("txtUrl")).Text="https://example.com/qa-redirect.zip";
            dialog.Show();
            dialog.UpdateLayout();
            Check(dialog.Icon!=null && dialog.FindResource("DmText")==System.Windows.Media.Brushes.White,"contrast resources");
            var root=(FrameworkElement)dialog.Content;
            foreach (int dpi in new[]{120,144,192})
            {
                double scale=dpi/96d;
                var rect=new Rect(0,0,root.ActualWidth+root.Margin.Left+root.Margin.Right,root.ActualHeight+root.Margin.Top+root.Margin.Bottom);
                var image=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(rect.Width*scale),
                    (int)Math.Ceiling(rect.Height*scale),dpi,dpi,System.Windows.Media.PixelFormats.Pbgra32);
                var visual=new System.Windows.Media.DrawingVisual();
                using(var dc=visual.RenderOpen())
                {
                    dc.DrawRectangle(System.Windows.Media.Brushes.Black,null,rect);
                    dc.PushTransform(new System.Windows.Media.ScaleTransform(-1,1,rect.Width/2,0));
                    dc.DrawRectangle(new System.Windows.Media.VisualBrush(root) { ViewboxUnits=System.Windows.Media.BrushMappingMode.Absolute,Viewbox=rect },null,rect);
                    dc.Pop();
                }
                image.Render(visual);
                var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
                using var file=File.Create(Path.Combine(output,$"contrast-{dpi}.png"));
                png.Save(file);
            }
            dialog.Close();
            Console.WriteLine("PASS black/white palette and 120/144/192 DPI bitmap renders");
        }
        finally { Application.Current.Resources.MergedDictionaries.Remove(contrast); }
    }

    static void ClipboardChecks()
    {
        const string first = "https://example.com/a.zip", second = "https://example.com/b.pdf";
        uint sequence = 1;
        int reads = 0;
        string value = first;
        bool race = false, busy = false;
        var events = new List<string>();
        var monitor = new ClipboardMonitor(() => sequence, () =>
        {
            reads++;
            if (busy) throw new System.Runtime.InteropServices.ExternalException();
            if (race) sequence++;
            return value;
        });
        monitor.NewUrlFound += text =>
        {
            events.Add(text);
            var urls = text.Split(Environment.NewLine);
            Window dialog;
            if (urls.Length == 1)
            {
                dialog = new InputDialog(suggestClipboard: false);
                ((TextBox)dialog.FindName("txtUrl")).Text = urls[0];
            }
            else
            {
                var group = new BulkAddDialog(urls, new[] { "QA" }, Settings.DataDirectory);
                Check(group.GetSelectedLinks().Count == 2, "bulk selection");
                dialog = group;
            }
            dialog.ShowInTaskbar = dialog.ShowActivated = false;
            dialog.Opacity = 0;
            dialog.ContentRendered += (_, _) =>
            {
                if (events.Count == 1)
                {
                    value = first + "\n" + first + "\n" + second;
                    sequence++;
                    monitor.Poll(); // modal dispatcher must not open a second dialog
                }
                dialog.Close();
            };
            dialog.ShowDialog();
        };
        monitor.Start();
        monitor.Poll();
        Check(reads == 0, "existing clipboard replay");
        sequence++;
        monitor.Poll();
        Check(events.SequenceEqual(new[] { first }), "nested review");
        monitor.Poll();
        monitor.Poll();
        Check(events.Count == 2 && events[1] == first + Environment.NewLine + second && reads == 2, "dedup/group");
        monitor.IsEnabled = false;
        monitor.Stop();
        sequence++;
        monitor.Poll();
        monitor.IsEnabled = true;
        monitor.Start();
        monitor.Poll();
        Check(reads == 2, "disabled or stale read");
        value = second;
        sequence++;
        busy = true;
        monitor.Poll();
        busy = false;
        race = true;
        monitor.Poll();
        race = false;
        Check(events.Count == 2, "busy or changing clipboard");
        monitor.Poll();
        sequence++;
        value = first;
        monitor.Poll();
        monitor.Stop();
        Check(events.Count == 4 && events[2] == second && events[3] == first, "consecutive events");
        Console.WriteLine("PASS synthetic clipboard sequence, no replay, opt-in persistence, busy/race retry, modal guard, duplicate, group, disable/re-enable, consecutive WPF dialogs");
    }

    sealed class Fixture(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            var response = respond(request);
            response.RequestMessage ??= request;
            return Task.FromResult(response);
        }
    }

    static HttpResponseMessage Redirect(string url) =>
        new(HttpStatusCode.Found) { Headers = { Location = new Uri(url, UriKind.RelativeOrAbsolute) } };

    static HttpResponseMessage Partial(long start = 0, long end = 0, long total = 32, string mime = "video/mp4")
    {
        var response = new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = new ByteArrayContent(new byte[1]) };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue(mime);
        response.Content.Headers.ContentRange = new ContentRangeHeaderValue(start, end, total);
        return response;
    }

    static async Task MetadataChecks()
    {
        const string episode = "https://dl.telewebion.ir/12345678-1234-1234-1234-123456789abc/0xabc/480p/";
        const string cdn = "https://dl-siloo.telewebion.ir/sample.mp4";
        foreach (string target in new[] { "http://dl-siloo.telewebion.ir/sample.mp4", "https://127.0.0.1/x.mp4",
            "https://dl-siloo.telewebion.ir.example.org/a.mp4", "https://dl-siloo.telewebion.ir:8080/sample.mp4",
            "https://user@dl-siloo.telewebion.ir/sample.mp4", "/sample.mp4", cdn + "#fragment", cdn + ".html" })
        {
            var transport = new Fixture(_ => Redirect(target));
            using var client = new HttpClient(new FileLinkInfo.EpisodeHandler(transport));
            await Reject(client);
            Check(transport.Calls == 1, "unsafe redirect followed");
        }
        async Task Reject(HttpClient client)
        {
            try { await FileLinkInfo.InspectAsync(episode, client, default); }
            catch (HttpRequestException ex) { Check(!ex.Message.Contains("temporary"), "temporary URL in error"); return; }
            throw new Exception("unexpected metadata acceptance");
        }
        foreach (var reply in new Func<HttpResponseMessage>[] {
            () => new(HttpStatusCode.Gone), () => new(HttpStatusCode.Forbidden), () => Redirect(cdn),
            () => Partial(1,1), () => Partial(0,1), () => Partial(mime:"text/html"),
            () => throw new HttpRequestException("temporary"),
            () => { var r=Partial(); r.Content.Headers.ContentLength=3; return r; } })
        {
            var transport = new Fixture(r => r.RequestUri!.Host == "dl.telewebion.ir" ? Redirect(cdn+"?temporary") : reply());
            using var client = new HttpClient(new FileLinkInfo.EpisodeHandler(transport));
            await Reject(client);
            Check(transport.Calls == 2, "unexpected retry");
        }
        int generation = 0;
        var success = new Fixture(r =>
        {
            if (r.RequestUri!.Host == "dl.telewebion.ir") return Redirect(cdn + "?temporary=" + ++generation);
            Check(r.RequestUri.Query == "?temporary=" + generation && r.Headers.Range?.ToString()=="bytes=4-4" &&
                  r.Headers.IfRange?.ToString()=="\"v1\"" && !r.Headers.Contains("Cookie") && r.Headers.Authorization==null,
                  "range or header forwarding");
            return Partial(4,4);
        });
        using var guarded = new HttpClient(new FileLinkInfo.EpisodeHandler(success));
        for (int i=0;i<2;i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, episode);
            req.Headers.Range = new RangeHeaderValue(4,4);
            req.Headers.IfRange = new RangeConditionHeaderValue(new EntityTagHeaderValue("\"v1\""));
            using var response = await guarded.SendAsync(req);
            Check(response.IsSuccessStatusCode, "refresh");
        }
        Check(generation == 2, "cached destination");
        Console.WriteLine("PASS episode 8 blocked targets, 8 invalid/expired replies, fresh redirect on retry, Range and If-Range");

        using var plain = new HttpClient(new Fixture(r =>
        {
            Check(r.Headers.Range?.ToString()=="bytes=0-0", "metadata probe");
            var response = Partial(mime:"application/zip");
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileNameStar="نمونه.zip" };
            response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://files.example.com/fixture.zip");
            return response;
        }));
        var info = await FileLinkInfo.InspectAsync("https://example.com/download", plain, default);
        Check(info is { Name:"نمونه.zip", Bytes:32, Ranges:true, Redirected:true, Host:"files.example.com" }, "generic metadata");
        Console.WriteLine("PASS generic metadata from synthetic HTTP 206, filename*, range, length, changed host");
    }

    static async Task LocalRedirect()
    {
        using var socket = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        using var server = new HttpListener();
        var origin = $"http://127.0.0.1:{port}/";
        server.Prefixes.Add(origin);
        server.Start();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        async Task Serve()
        {
            for (int i = 0; i < 2; i++)
            {
                var ctx = await server.GetContextAsync().WaitAsync(timeout.Token);
                using var response = ctx.Response;
                Check(ctx.Request.Headers["Range"]=="bytes=0-0" && ctx.Request.Headers["Cookie"]==null,
                    "invalid metadata request");
                if (i==0) response.Redirect(origin+"qa-redirect.zip");
                else
                {
                    response.StatusCode=206;
                    response.ContentType="application/zip";
                    response.AddHeader("Content-Range","bytes 0-0/1024");
                    response.ContentLength64=1;
                    await response.OutputStream.WriteAsync(new byte[]{0x50},timeout.Token);
                }
            }
        }
        var serving = Serve();
        // Only the test transport accepts loopback. Production uses RemoteDownloadPolicy.
        using var local = new HttpClient(new HttpClientHandler { UseProxy=false, UseCookies=false, MaxAutomaticRedirections=1 });
        var info = await FileLinkInfo.InspectAsync(origin+"start",local,timeout.Token);
        await serving;
        Console.WriteLine($"Loopback bytes={info.Bytes} range={info.Ranges} redirect={info.Redirected}");
        Check(info is { Bytes:1024, Ranges:true, Redirected:true, Name:"qa-redirect.zip" }, "loopback redirect");
        try { await FileLinkInfo.InspectAsync(origin+"start",timeout.Token); throw new Exception("production accepted loopback"); }
        catch (HttpRequestException) { }
        Console.WriteLine("PASS actual HTTP 302 -> 206, one byte, 1024 reported, production rejects local URL");
    }

    sealed class LocalTestPort(int port) : DelegatingHandler(new HttpClientHandler
        { UseCookies=false, AllowAutoRedirect=false, UseProxy=false })
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Check(request.RequestUri!.Host == "127.0.0.1", "nonlocal bridge");
            request.RequestUri = new UriBuilder(request.RequestUri) { Port=port }.Uri;
            return base.SendAsync(request, token);
        }
    }

    public static async Task Review(int port, DownloadManagerH.Models.DownloadManager manager)
    {
        const string url = "https://example.com/qa-redirect.zip";
        var browserFrame = Environment.GetEnvironmentVariable("HSUITE_QA_FRAME");
        var json = browserFrame ?? JsonSerializer.Serialize(new { version=1, action="review", urls=new[]{url} });
        using var doc = JsonDocument.Parse(json);
        Check(doc.RootElement.GetProperty("urls").GetArrayLength()==1 && doc.RootElement.GetProperty("urls")[0].GetString()==url,
              "unexpected QA input");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = timeout.Token;
        using var frame = new MemoryStream();
        await Protocol.WriteAsync(frame,doc.RootElement,ct);
        frame.Position=0;
        var payload=await Protocol.ReadAsync(frame,ct);
        using var bridge = new DesktopBridge(()=>(true,Settings.PluginApiToken),()=>throw new Exception("unexpected launch"),
            new LocalTestPort(port),()=>true);
        bool clicked=false;
        var timer = new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(40) };
        timer.Tick += (_,_) =>
        {
            var dialog = Application.Current.Windows.OfType<InputDialog>().FirstOrDefault();
            if (dialog==null || !dialog.IsLoaded) return;
            timer.Stop();
            if (dialog.Url != url || dialog.FileName!="qa-redirect.zip") { dialog.Close(); return; }
            clicked = true;
            ((Button)dialog.FindName("QueueTransfer")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        timer.Start();
        var reply = await Protocol.HandleAsync(payload!,bridge.ForwardAsync,ct);
        timer.Stop();
        var result = JsonSerializer.SerializeToElement(reply);
        Check(clicked && result.TryGetProperty("handoffApproved",out var flag) && flag.GetBoolean() &&
              manager.Downloads.Count==2 && manager.Downloads.Last().Url==url &&
              manager.Downloads.Last().Status==DownloadStatus.Pending, "desktop handoff");
        Console.WriteLine($"PASS {(browserFrame==null?"synthetic":"external fixture")} frame -> Protocol -> DesktopBridge -> authenticated loopback -> compiled WPF QueueTransfer -> pending, no download");
    }
}
