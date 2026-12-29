using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DownloadManagerH.Models;
using DownloadManagerH.Models.Logging;
using DownloadManagerH.Windows.Dialog;

internal static class Program
{
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }

    [STAThread]
    public static int Main(string[] args)
    {
        if(args.Length != 3) throw new Exception("usage: VideoQA <visual|engine> <fixture> <output>");
        if(args[0]=="visual") { Visual(args[2]); return 0; }
        if(args[0]=="engine") { Engine(args[1],args[2]).GetAwaiter().GetResult(); return 0; }
        throw new Exception("invalid mode");
    }

    static void Visual(string output)
    {
        Directory.CreateDirectory(output);
        var app = new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        foreach(var theme in new[]{"ModernThemeEnhanced","DarkTheme"})
        {
            app.Resources.MergedDictionaries.Clear();
            foreach(var name in new[]{"ModernTheme","ColorfulIcons","DownloadGlass",theme})
                app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/DownloadManagerH;component/res/"+name+".xaml")});
            foreach(var size in new[]{(490,460),(680,740)})
            {
                var dlg=new VideoDownloadDialog(new[]{"نمونه"},output,4,false);
                var url=(TextBox)dlg.FindName("videoUrl");
                var nameBox=(TextBox)dlg.FindName("videoName");
                var permitted=(CheckBox)dlg.FindName("permission");
                var queue=(Button)dlg.FindName("queueButton");
                var start=(Button)dlg.FindName("startButton");
                var tabs=(TabControl)dlg.FindName("videoTabs");
                Check(queue.Visibility==Visibility.Collapsed && start.Visibility==Visibility.Collapsed,"official tab hides queue buttons");
                tabs.SelectedIndex=1;
                Check(!queue.IsEnabled && !start.IsEnabled,"empty disabled");
                url.Text="https://www.youtube.com/watch?v=fixture";
                permitted.IsChecked=true;
                Check(!queue.IsEnabled && !start.IsEnabled,"youtube watch disabled for direct queue");
                url.Text="https://example.test/fixture.mp4";
                Check(nameBox.Text=="fixture.mp4","auto-name");
                Check(queue.IsEnabled && start.IsEnabled,"valid link and consent");
                nameBox.Text="wrong.exe";
                Check(!queue.IsEnabled && !start.IsEnabled,"wrong extension");
                nameBox.Text="fixture.mp4";
                permitted.IsChecked=false;
                Check(!queue.IsEnabled,"permission gate");
                permitted.IsChecked=true;
                var root=(FrameworkElement)dlg.Content;
                var w=size.Item1-16;var h=size.Item2-42;
                foreach(var tab in new[]{0,1})
                {
                    tabs.SelectedIndex=tab;
                    root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
                    Check(root.ActualWidth<=w+1 && root.ActualHeight<=h+1,"layout overflow");
                    if(tab==1)Check(queue.ActualWidth>0&&start.ActualWidth>0&&start.IsEnabled,"footer visible");
                    else Check(queue.Visibility==Visibility.Collapsed && start.Visibility==Visibility.Collapsed,"official actions only");
                    var rt=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
                    var background=new DrawingVisual();
                    using(var dc=background.RenderOpen()) dc.DrawRectangle((Brush)app.FindResource("DmGlassCanvas"),null,new Rect(0,0,w,h));
                    rt.Render(background);rt.Render(root);
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(rt));
                    using(var stream=File.Create(Path.Combine(output,$"video-{theme}-{size.Item1}-tab{tab}.png")))png.Save(stream);
                    Console.WriteLine($"PASS compiled dialog {theme} {size.Item1}x{size.Item2} tab {tab}: direct file, consent, invalid filename, footer");
                }
            }
        }
        app.Shutdown();
    }

    static async Task Engine(string fixture,string output)
    {
        Directory.CreateDirectory(output);
        var data=File.ReadAllBytes(fixture);
        Check(data.Length>32,"fixture too short");
        foreach(var bad in new[]{"https://youtube.com/watch?v=test","https://youtu.be/example","https://x.googlevideo.com/video.mp4","https://youtube.com./x.mp4","https://music.youtube.com/x.mp4","https://youtube-nocookie.com/x.mp4","https://example.test/x.mp3","https://example.test/live.m3u8","https://example.test/x.mp4?token=testing","https://secret@example.test/x.mp4","https://example.test/file.mp4#part","https://example.test/%2Fvideo.mp4","https://example.test/CON.mp4","http://example.test/a.mp4","file:///tmp/demo.mp4"})
            Check(!VideoDownloadSource.TryGetDirectFile(bad,out _,out _,out _),"unexpectedly accepted "+bad);
        Check(VideoDownloadSource.TryGetDirectFile("https://example.test/hello%20world.webm",out _,out var n,out _)&&n=="hello world.webm","direct public filename");
        Check(!VideoDownloadSource.TryBuildItem("https://example.test/direct.mp4","direct.mp4",output,"",4,false,out _,out _),"explicit consent required");
        Console.WriteLine("PASS 15 blocked addresses, video extension, filename, and permission validation");
        var tcp=new TcpListener(IPAddress.Loopback,0);tcp.Start();int port=((IPEndPoint)tcp.LocalEndpoint).Port;tcp.Stop();
        using var listener=new HttpListener();listener.Prefixes.Add($"http://127.0.0.1:{port}/");listener.Start();
        int forbiddenHits=0;
        var loop=Task.Run(async()=> {
            while(listener.IsListening){
                HttpListenerContext ctx;
                try{ctx=await listener.GetContextAsync();}catch{break;}
                _=Task.Run(async()=>{
                    try{
                        string? route=ctx.Request.Url?.AbsolutePath;
                        if(route=="/redirect.mp4"){ctx.Response.Redirect("/forbidden.mp4");return;}
                        if(route=="/forbidden.mp4")Interlocked.Increment(ref forbiddenHits);
                        long start=0,end=data.Length-1;
                        string? range=ctx.Request.Headers["Range"];
                        if(range?.StartsWith("bytes=")==true){var part=range[6..].Split('-');start=long.Parse(part[0]);end=long.Parse(part[1]);ctx.Response.StatusCode=206;ctx.Response.Headers["Content-Range"]=$"bytes {start}-{end}/{data.Length}";}
                        ctx.Response.ContentType=route=="/bad.mp4" || (route=="/change.mp4" && end>0) ? "text/html" : "video/mp4";
                        ctx.Response.ContentLength64=end-start+1;ctx.Response.Headers["Accept-Ranges"]="bytes";ctx.Response.Headers["ETag"]="\"video-fixture-v1\"";
                        await ctx.Response.OutputStream.WriteAsync(data.AsMemory((int)start,(int)(end-start+1)));
                    }catch{}finally{ctx.Response.Close();}
                });
            }
        });
        DownloadManagerH.App.appName="HSuite-VideoQA-"+Guid.NewGuid().ToString("N");
        Settings.DefaultDownloadPath=output;
        Settings.EnableTrafficWatchIntegration=false;
        using var manager=new DownloadManagerH.Models.DownloadManager(LoggerFactory.CreateMemoryLogger());
        try
        {
            DownloadItem Queue(string route)
            {
                Check(VideoDownloadSource.TryBuildItem($"http://127.0.0.1:{port}/{route}",route,output,"ویدیوها",4,true,out var item,out var error),"fixture creation failed: "+error);
                manager.AddDownload(item!);manager.SaveDownloads();return item!;
            }
            var good=Queue("fixture.mp4");
            Check(await manager.StartDownloadAsync(good) && good.Status==DownloadStatus.Completed, "normal video queue failed");
            Check(SHA256.HashData(File.ReadAllBytes(Path.Combine(output,good.FileName))).SequenceEqual(SHA256.HashData(data)),"downloaded bytes wrong");
            Console.WriteLine("PASS authorized silent local MP4, 4-range actual queue and SHA-256 integrity");
            manager.SaveDownloads();
            using(var loaded=new DownloadManagerH.Models.DownloadManager(LoggerFactory.CreateMemoryLogger())){
                loaded.LoadDownloads();Check(loaded.Downloads.Any(d=>d.FileName==good.FileName&&d.AuthorizedDirectVideo&&d.Status==DownloadStatus.Completed),"saved queue flag lost");
            }
            foreach(string route in new[]{"redirect.mp4","bad.mp4","change.mp4"})
            {
                var bad=Queue(route);Check(!await manager.StartDownloadAsync(bad)&&bad.Status!=DownloadStatus.Completed&&!File.Exists(Path.Combine(output,route)),"invalid response saved "+route);
            }
            Check(forbiddenHits==0,"redirect was followed");
            Console.WriteLine("PASS saved queue flag; redirects never followed, invalid MIME rejected at probe and parts");
        }
        finally{listener.Stop();await loop;}
    }
}
