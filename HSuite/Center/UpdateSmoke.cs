using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace H.Center;
internal sealed class UpdateSmoke : HttpMessageHandler
{
    sealed class SilentStream : MemoryStream
    {
        internal bool ReadStarted;
        public override bool CanSeek=>false;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken token=default)
        { ReadStarted=true; await Task.Delay(Timeout.InfiniteTimeSpan,token); return 0; }
    }
    SilentStream? silent;
    readonly byte[] payload="invalid installer"u8.ToArray();
    string version=new Version(Updater.Current.Major,Updater.Current.Minor,Updater.Current.Build+1).ToString(),mode="ok";
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
    {
        if(mode=="offline")throw new HttpRequestException();
        if(request.RequestUri!.Host=="api.github.com"){
            if(request.RequestUri.AbsolutePath!="/repos/hamerstandr/H-Suite/releases/latest")throw new Exception("endpoint");
            if(mode=="notfound")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            if(mode=="rate")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            string name=mode=="qa"?"QA.exe":"H-Suite-Setup.exe";
            var asset=new{name,size=payload.Length,state="uploaded",content_type="application/octet-stream",
                digest=mode=="nodigest"?null:"sha256:"+Convert.ToHexString(SHA256.HashData(payload)),
                browser_download_url=mode=="url"?"https://example.invalid/a":$"https://github.com/hamerstandr/H-Suite/releases/download/v{version}/{name}"};
            return Task.FromResult(new HttpResponseMessage{Content=new StringContent(JsonSerializer.Serialize(new{
                tag_name="v"+version,body="آزمون نسخهٔ پایدار و نمایش تغییرات",prerelease=mode=="preview",draft=mode=="draft",assets=mode=="duplicate"?new[]{asset,asset}:new[]{asset}}))});
        }
        if(mode=="stall")return Task.FromResult(new HttpResponseMessage{Content=new StreamContent(silent=new SilentStream())});
        if(mode=="approved-redirect" && request.RequestUri.Host=="github.com")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TemporaryRedirect){Headers={Location=new Uri("https://release-assets.githubusercontent.com/fixture")}});
        if(mode=="redirect")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Found){Headers={Location=new Uri("https://example.invalid/file")}});
        return Task.FromResult(new HttpResponseMessage{Content=new ByteArrayContent(mode=="tamper"?new byte[payload.Length]:payload)});
    }

    internal static void Run(string output)
    {
        Directory.CreateDirectory(output);
        var app=Application.Current;
        var win=new Window{Width=460,Height=390,FlowDirection=FlowDirection.RightToLeft};
        CenterChrome.Window(win,"update");
        var panel=new StackPanel{Margin=new Thickness(16)};
        panel.FlowDirection=FlowDirection.RightToLeft;
        var surface=new Border{FlowDirection=FlowDirection.LeftToRight,Background=new SolidColorBrush(Color.FromRgb(22,41,58)),Child=CenterChrome.Card(panel)};
        win.Content=surface;
        var fixture=new UpdateSmoke();
        using var client=new HttpClient(fixture);
        StudioDirection.AddPicker(panel);
        UpdatePanel.Attach(win,panel,client);
        int result=1;
        app.Dispatcher.InvokeAsync(new Action(async ()=>{
            try{
                async Task Reject(Func<Task> action){
                    try{await action();}catch(UpdateUnavailableException){return;}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}catch(HttpRequestException){return;}
                    throw new Exception("accepted "+fixture.mode);
                }
                foreach(var test in new[]{"draft","preview","url","qa","offline","notfound","rate","duplicate","nodigest"}){
                    fixture.mode=test;await Reject(()=>Updater.Check(client,default));
                }
                fixture.mode="ok";
                foreach(var v in new[]{Updater.Current.ToString(),"1.2.1"}){
                    fixture.version=v;if(await Updater.Check(client,default)!=null)throw new Exception("replay");
                }
                fixture.version=new Version(Updater.Current.Major,Updater.Current.Minor,Updater.Current.Build+1).ToString();
                var release=await Updater.Check(client,default)??throw new Exception("no update");
                await Updater.Fetch(client,release,Stream.Null,new Progress<int>(),default);
                fixture.mode="approved-redirect";
                using(var outputBytes=new MemoryStream()){
                    await Updater.Fetch(client,release,outputBytes,new Progress<int>(),default);
                    if(!outputBytes.ToArray().SequenceEqual(fixture.payload))throw new Exception("redirect payload");
                }
                fixture.mode="ok";
                await Reject(()=>Updater.Fetch(client,release with {Url=new Uri("https://example.invalid/file")},Stream.Null,new Progress<int>(),default));
                if(!Updater.Configured)await Reject(()=>Updater.Install(client,release,new Progress<int>(),()=>throw new Exception("consent reached"),default));
                fixture.mode="stall";
                var clock=Stopwatch.StartNew();
                await Reject(()=>Updater.Fetch(client,release,Stream.Null,new Progress<int>(),default,TimeSpan.FromMilliseconds(100)));
                if(fixture.silent?.ReadStarted!=true || clock.Elapsed<TimeSpan.FromMilliseconds(50) || clock.Elapsed>TimeSpan.FromSeconds(3))throw new Exception("idle deadline");
                foreach(var test in new[]{"tamper","redirect"}){
                    fixture.mode=test;await Reject(()=>Updater.Fetch(client,release,Stream.Null,new Progress<int>(),default));
                }
                var file=Path.Combine(output,"fixture-"+Guid.NewGuid().ToString("N")+".exe");
                await File.WriteAllBytesAsync(file,fixture.payload);
                try{
                    await Reject(()=>Updater.VerifyPublisher(file,new string('0',64),default));
                    await Reject(()=>{Updater.VerifyIdentity(FileVersionInfo.GetVersionInfo(file),release.Version);return Task.CompletedTask;});
                }finally{File.Delete(file);}
                if(File.Exists(Path.Combine(output,"H-Suite-Setup.exe"))){
                    var setup=Path.Combine(output,"H-Suite-Setup.exe");
                    var info=FileVersionInfo.GetVersionInfo(setup);
                    if(info.FileDescription?.TrimEnd(' ')!="H Suite QA Only" )throw new Exception("Missing QA marker");
                    await Reject(()=>Updater.VerifyPublisher(setup,new string('0',64),default));
                    await Reject(()=>{Updater.VerifyIdentity(info,release.Version);return Task.CompletedTask;});
                    File.WriteAllText(Path.Combine(output,"qa-rejected.txt"),info.FileDescription+" "+info.FileVersion);
                }
                var picker=panel.Children.OfType<CheckBox>().First();
                if(win.FlowDirection!=FlowDirection.LeftToRight)throw new Exception("default direction");
                foreach(var rtl in new[]{true,false}){
                    picker.IsChecked=rtl;picker.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                    if(win.FlowDirection!=(rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight))throw new Exception("direction change");
                }
                var check=panel.Children.OfType<Button>().First();
                foreach(var test in new[]{"offline","notfound","qa","rate","ok"}){
                    fixture.mode=test;
                    check.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    for(int i=0;!check.IsEnabled&&i<100;i++)await Task.Delay(20);
                    var text=panel.Children.OfType<TextBlock>().Single().Text;
                    if(!check.IsEnabled || !text.Contains(test switch {"offline"=>"اتصال","notfound"=>"انتشار پایدار عمومی","qa"=>"بستهٔ نصب رسمی","rate"=>"موقتاً",_=>fixture.version}))throw new Exception(text);
                }
                foreach(var flow in new[]{FlowDirection.LeftToRight,FlowDirection.RightToLeft}){
                panel.FlowDirection=flow;
                picker.IsChecked=flow==FlowDirection.RightToLeft;
                surface.Measure(new Size(420,330));surface.Arrange(new Rect(0,0,420,330));surface.UpdateLayout();
                var bitmap=new RenderTargetBitmap(420,330,96,96,PixelFormats.Pbgra32);bitmap.Render(surface);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using(var stream=File.Create(Path.Combine(output,flow+".png")))png.Save(stream);
                }
                File.WriteAllText(Path.Combine(output,"result.txt"),"PASS stable/equal/replay, preview/draft, QA/missing asset, rate-limit/404, duplicate/missing digest, origin/approved redirect, digest, blocked body timeout, unsigned, identity, no-pin install, network failure and WPF retry");
                result=0;
            }catch(Exception ex){File.WriteAllText(Path.Combine(output,"result.txt"),ex.ToString());}
            finally{app.Shutdown(result);}
        }));
        app.Run();
        Environment.ExitCode=result;
    }
}
