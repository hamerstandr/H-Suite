using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using QRCoder;
using H.Core;
namespace H.Center;

public sealed class LinkWindow:Window
{
    readonly TextBox url=new(){Padding=new Thickness(10)};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,14)};
    readonly Image qr=new(){Height=270,Width=270};
    readonly Button start=new(){Content="شروع نشست خصوصی",Padding=new Thickness(12)};
    readonly CancellationTokenSource life=new();
    X509Certificate2? nativeCertificate;
    SharedAudio? sharedAudio;
    readonly Button nativeStart=new(){Content="جفت‌سازی امن اندروید",Padding=new Thickness(12)};
    readonly TextBox nativeCode=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Visibility=Visibility.Collapsed};
    readonly TextBox manualDetails=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Visibility=Visibility.Collapsed,FlowDirection=FlowDirection.LeftToRight,Padding=new Thickness(10)};
    LanDiscovery? discovery;
    WebApplication? server;
    readonly string mode;
    readonly Func<string>? summary;
    public LinkWindow(string name,Func<string>? snapshot=null){
        summary=snapshot;
        mode=name;
        Title="H."+char.ToUpper(name[0])+name.Substring(1);
        Width=555;Height=755;
        MinWidth=420;MinHeight=485;
        IconKit.WindowIcon(this,name=="dashboard"?"server":name);
        IconKit.Track(start,"link");IconKit.Track(nativeStart,"phone");
        var panel=new StackPanel{Margin=new Thickness(24)};
        Content=new ScrollViewer{Content=panel};
        panel.Children.Add(new TextBlock{Text=Title,FontSize=30});
        panel.Children.Add(new TextBlock{Text="Private HTTPS address • 15 minutes\n"+(name switch{
            "dashboard"=>"Read-only view of connected apps. No files or controls.",
            "drop"=>"Only selected files. Approve incoming files on this computer.",
            "remote"=>"Start the H Suite central server. The paired phone can control playback and resumable downloads.",
            "clipboard"=>"Confirm each text exchange on this computer.",
            _=>"Only selected photos. Recipients can save copies."
        }),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,14)});
        url.Text=Environment.GetEnvironmentVariable("HSUITE_URL")??("https://"+(Environment.GetEnvironmentVariable("HSUITE_LAN_IP")??"localhost")+":17484/");
        TextBlock Step(string caption)=>new(){Text=caption,FontSize=15,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,6),TextWrapping=TextWrapping.Wrap};
        panel.Children.Add(Step("مرحله ۱ • شبکهٔ مطمئن و نشانی رایانه"));
        panel.Children.Add(url);
        panel.Children.Add(Step("مرحله ۲ • انتخاب روش اتصال"));
        panel.Children.Add(nativeStart);panel.Children.Add(start);
        panel.Children.Add(Step("مرحله ۳ • اسکن، ورود دستی یا یافتن خودکار در گوشی"));
        panel.Children.Add(status);panel.Children.Add(qr);panel.Children.Add(nativeCode);panel.Children.Add(manualDetails);
        nativeStart.Click+=async(_,_)=>{
            nativeStart.IsEnabled=false;start.IsEnabled=false;
            try{if(server!=null)await Stop();else await Launch(true);}
            catch(Exception e){await Stop();status.Text=e.Message;}
            finally{nativeStart.IsEnabled=true;start.IsEnabled=true;}
        };
        start.Click+=async(_,_)=>{
            start.IsEnabled=false;nativeStart.IsEnabled=false;
            try{if(server!=null)await Stop();else await Launch();}
            catch(Exception e){await Stop();status.Text=e.Message;}
            finally{start.IsEnabled=true;nativeStart.IsEnabled=true;}
        };
        Closed+=async(_,_)=>{life.Cancel();await Stop();};
    }
    async Task Launch(bool native=false){
        if(native){
            var configured=Environment.GetEnvironmentVariable("HSUITE_LAN_IP");
            if(Uri.TryCreate(url.Text.Trim(),UriKind.Absolute,out var supplied) && IPAddress.TryParse(supplied.Host,out var parsed) && PrivateIPv4(parsed)) configured=parsed.ToString();
            var candidates=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && (n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType==NetworkInterfaceType.Ethernet)).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address).Where(PrivateIPv4).Distinct().ToArray();
            var chosen=candidates.FirstOrDefault(a=>a.ToString()==configured);
            if(chosen==null && candidates.Length==1)chosen=candidates[0];
            if(chosen==null)throw new InvalidOperationException("Enter the private Wi-Fi/Ethernet IPv4 as https://IP:17484/; choose the same trusted network as the phone.");
            url.Text="https://"+chosen+":17484/";
            if(MessageBox.Show(this,"Start a 15-minute private session on "+chosen+"? Use only your trusted local network. No firewall settings are changed.",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        }
        var address=new Uri(url.Text.Trim());
        if(address.Scheme!="https" || address.PathAndQuery!="/" || address.Fragment!="" || address.UserInfo!="")
            throw new InvalidOperationException("Enter a private HTTPS origin without a path.");
        var files=Array.Empty<string>();
        if(mode is "gallery" or "drop"){
            var pick=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter=mode=="gallery"?"Photos|*.jpg;*.jpeg;*.png;*.webp":"Files|*.*"};
            if(pick.ShowDialog(this)==true)files=pick.FileNames;
            else if(mode=="gallery")return;
        }
        // Optional stream: the desktop user explicitly selects exactly one track.
        // No selected file = desktop playback controls only.
        if(native && mode=="remote" && MessageBox.Show(this,
            "می‌خواهید یک آهنگ محلی را برای شنیدن روی گوشی به اشتراک بگذارید؟ فقط همان فایل، تا پایان این اتصال در دسترس است.",
            Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
            var pick=new Microsoft.Win32.OpenFileDialog{Multiselect=false,CheckFileExists=true,
                Filter="Audio|*.mp3;*.wav;*.flac;*.ogg;*.oga;*.m4a;*.m4b;*.aac"};
            if(pick.ShowDialog(this)==true)sharedAudio=SharedAudio.Select(pick.FileName);
        }
        var lan=Environment.GetEnvironmentVariable("HSUITE_LAN_IP");
        var ip=native?IPAddress.Parse(address.Host):string.IsNullOrEmpty(lan)?IPAddress.Loopback:IPAddress.Parse(lan);
        var bytes=ip.GetAddressBytes();
        X509Certificate2? cert=null;
        if(native){
            nativeCertificate=CreateNativeCertificate(ip);cert=nativeCertificate;
        }else if(!ip.Equals(IPAddress.Loopback)){
            if(bytes.Length!=4 || !(bytes[0]==10 || bytes[0]==192&&bytes[1]==168 || bytes[0]==172&&bytes[1]>=16&&bytes[1]<=31))
                throw new InvalidOperationException("Private IPv4 required");
            using var store=new X509Store(StoreName.My,StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);
            cert=store.Certificates.Cast<X509Certificate2>().FirstOrDefault(c=>c.HasPrivateKey&&c.NotBefore<DateTime.Now&&c.NotAfter>DateTime.Now&&
                string.Equals(c.Thumbprint,Environment.GetEnvironmentVariable("HSUITE_TLS_CERT"),StringComparison.OrdinalIgnoreCase));
            if(cert==null || address.Port!=17484)throw new InvalidOperationException("Set HSUITE_TLS_CERT and use HTTPS port 17484.");
        }else if(address.IsLoopback) throw new InvalidOperationException("Set HSUITE_LAN_IP and HSUITE_TLS_CERT or enter a private HTTPS proxy forwarding to 127.0.0.1:17484.");
        var key=Token();
        var app=Create(mode,files,key,ip,cert,Approve,summary,native?ConfirmNativePair:null,sharedAudio);
        server=app;
        await app.StartAsync(life.Token);
        if(life.IsCancellationRequested){await Stop();return;}
        string qrPayload=native?"HSUITE1|"+ip+"|17484|"+cert!.GetCertHashString(HashAlgorithmName.SHA256)+"|"+key:address.AbsoluteUri+"#"+key;
        if(native){
            nativeCode.Text=qrPayload;nativeCode.Visibility=Visibility.Visible;
            manualDetails.Text="IP: "+ip+"\nPort: 17484\nFingerprint (SHA-256): "+cert!.GetCertHashString(HashAlgorithmName.SHA256)+"\nCode: "+key;
            manualDetails.Visibility=Visibility.Visible;
            discovery=LanDiscovery.Start(ip,life.Token);
        }
        using var data=QRCodeGenerator.GenerateQrCode(qrPayload,QRCodeGenerator.ECCLevel.M);
        using var image=new PngByteQRCode(data);
        using var stream=new MemoryStream(image.GetGraphic(8));
        var bitmap=new BitmapImage();
        bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();
        qr.Source=bitmap;
        start.Content="قطع ارتباط";nativeStart.Content="قطع ارتباط اندروید";url.IsReadOnly=true;
        status.Text=native?"با دوربین گوشی QR را اسکن و متن HSUITE1 را در برنامهٔ اندروید وارد کنید. برای جفت‌سازی از همین رایانه تأیید می‌گیریم.":"QR را فقط با گوشی خودتان اسکن کنید. برای لغو دسترسی این پنجره را ببندید.";
        if(native)status.Text+=discovery!=null?"\nنشانی این رایانه در اسکن خودکار قابل شناسایی است.":"\nاسکن خودکار در این شبکه در دسترس نیست؛ از QR یا ورود دستی استفاده کنید.";
        if(sharedAudio!=null)status.Text+="\nآهنگ انتخاب‌شده برای گوشی: "+sharedAudio.Name;
        _=Expire(app);
    }
    internal static bool PrivateIPv4(IPAddress ip){var b=ip.GetAddressBytes();return b.Length==4 && (b[0]==10 || b[0]==192&&b[1]==168 || b[0]==172&&b[1]>=16&&b[1]<=31) && b[3]!=0 && b[3]!=255;}
    internal static X509Certificate2 CreateNativeCertificate(IPAddress ip){
        if(!PrivateIPv4(ip) && !ip.Equals(IPAddress.Loopback))throw new InvalidOperationException("Private IPv4 required");
        using var rsa=RSA.Create(2048);
        var req=new CertificateRequest("CN="+ip,rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var san=new SubjectAlternativeNameBuilder();san.AddIpAddress(ip);req.CertificateExtensions.Add(san.Build());
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));
        var usages=new OidCollection{new Oid("1.3.6.1.5.5.7.3.1")};req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(usages,true));
        using var generated=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddMinutes(15));
        byte[] pfx=generated.Export(X509ContentType.Pfx);
        try{return X509CertificateLoader.LoadPkcs12(pfx,null,X509KeyStorageFlags.UserKeySet);}finally{CryptographicOperations.ZeroMemory(pfx);}
    }
    async Task<bool> ConfirmNativePair(){
        // Single-use protocol: stop advertising as soon as a valid pairing code reaches us.
        await StopDiscovery();
        return await Dispatcher.InvokeAsync(()=>server!=null&&!life.IsCancellationRequested&&MessageBox.Show(this,"Allow the phone holding this pairing code to connect for this session?",Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes).Task;
    }
    async Task StopDiscovery(){
        var current=Interlocked.Exchange(ref discovery,null);
        if(current!=null)await current.DisposeAsync();
    }
    static string Token()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    async Task Expire(WebApplication app){
        try{await Task.Delay(TimeSpan.FromMinutes(15),life.Token);if(server==app)await Stop();}
        catch(OperationCanceledException){}
    }
    async Task Stop(){
        var app=server;server=null;var audio=Interlocked.Exchange(ref sharedAudio,null);var cert=Interlocked.Exchange(ref nativeCertificate,null);
        try{await StopDiscovery();manualDetails.Text="";manualDetails.Visibility=Visibility.Collapsed;qr.Source=null;status.Text="";url.IsReadOnly=false;start.Content="شروع نشست خصوصی";nativeStart.Content="جفت‌سازی امن اندروید";nativeCode.Text="";nativeCode.Visibility=Visibility.Collapsed;
        if(app!=null){
            using var limit=new CancellationTokenSource(1200);
            try{await app.StopAsync(limit.Token);}catch(OperationCanceledException){}
            await app.DisposeAsync();
        }
        }finally{audio?.Dispose();cert?.Dispose();}
    }
    Task<string?> Approve(string action,string value)=>Dispatcher.InvokeAsync<string?>(()=>{
        if(server==null || life.IsCancellationRequested)return null;
        if(action=="file"){
            var save=new Microsoft.Win32.SaveFileDialog{FileName="received.bin",Title="Save incoming file • "+value+" bytes",OverwritePrompt=true};
            return save.ShowDialog(this)==true && !File.Exists(save.FileName)?save.FileName:null;
        }
        bool read=action=="read";
        string text=read?Clipboard.GetText():value;
        if(text.Length>8192)return null;
        string prompt=read?"Send this clipboard text to the paired phone?":"Replace the computer clipboard with this text?";
        if(MessageBox.Show(this,prompt+"\n\n"+text.Substring(0,Math.Min(text.Length,300))+"\n("+text.Length+")",Title,
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes || server==null)return null;
        if(!read)Clipboard.SetText(text);
        return read?text:"OK";
    }).Task;
    internal static WebApplication Create(string mode,string[] files,string key,IPAddress ip,X509Certificate2? cert,Func<string,string,Task<string?>> confirm,Func<string>? snapshot=null,Func<Task<bool>>? confirmPair=null,SharedAudio? audio=null,int port=17484)
    {
        var builder=WebApplication.CreateSlimBuilder(Array.Empty<string>());
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(o=>{
            o.Limits.MaxConcurrentConnections=12;o.Limits.MaxRequestBodySize=256L*1024*1024;
            if(cert==null)o.Listen(IPAddress.Loopback,port);
            else o.Listen(ip,port,p=>p.UseHttps(cert));
        });
        var app=builder.Build();var session=Token();int paired=0,busy=0;
        var page=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"companion.html"));
        app.Use(async(ctx,next)=>{
            var req=ctx.Request;
            ctx.Response.Headers["Cache-Control"]="no-store";
            ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
            ctx.Response.Headers["Content-Security-Policy"]="default-src 'self'; frame-ancestors 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; base-uri 'none'";
            ctx.Response.Headers["Referrer-Policy"]="no-referrer";
            if(req.Path!="/" && (req.Headers["Sec-Fetch-Site"]=="cross-site" ||
              (req.Method=="POST" && req.Headers["X-HSuite"]!="1") ||
              (req.Path!="/pair" && (paired!=1 || req.Cookies["h_"+mode]!=session)))){
                ctx.Response.StatusCode=403;return;
            }
            await next();
        });
        app.MapGet("/",()=>Results.Content(page,"text/html; charset=utf-8"));
        bool audioEnabled=mode=="remote"&&audio!=null&&confirmPair!=null;
        IResult SessionInfo()=>Results.Json(new{mode,names=files.Select(p=>Path.GetFileName(p)).ToArray(),audio=audioEnabled,audioName=audioEnabled?audio!.Name:null});
        app.MapGet("/session",SessionInfo);
        app.MapPost("/pair",async Task<IResult> (HttpContext ctx)=>{
            if(ctx.Request.Headers["X-Code"]!=key || Interlocked.Exchange(ref paired,1)!=0)return Results.Unauthorized();
            if(confirmPair!=null && (!await confirmPair() || ctx.RequestAborted.IsCancellationRequested))return Results.StatusCode(403);
            ctx.Response.Cookies.Append("h_"+mode,session,new CookieOptions{HttpOnly=true,SameSite=SameSiteMode.Strict,Secure=true,MaxAge=TimeSpan.FromMinutes(15)});
            return SessionInfo();
        });
        if(mode is "gallery" or "drop"){
            app.MapGet("/file/{id:int}",IResult (int id)=>{
                if(id<0 || id>=files.Length)return Results.NotFound();
                var f=files[id];
                if(mode=="drop")return Results.File(f,"application/octet-stream",Path.GetFileName(f),enableRangeProcessing:true);
                string? type=Path.GetExtension(f).ToLowerInvariant() switch{".png"=>"image/png",".jpg" or ".jpeg"=>"image/jpeg",".webp"=>"image/webp",_=>null};
                return type==null?Results.NotFound():Results.File(f,type);
            });
        }
        if(mode=="drop")app.MapPost("/upload",async Task<IResult> (HttpContext ctx)=>{
            var n=ctx.Request.ContentLength;
            if(n is null or <=0 or >268435456 || Interlocked.Exchange(ref busy,1)!=0)return Results.BadRequest();
            try{
                var target=await confirm("file",n.ToString()!);
                if(target==null || ctx.RequestAborted.IsCancellationRequested)return Results.StatusCode(403);
                string tmp=target+"."+Guid.NewGuid().ToString("N")+".part";
                try{
                    await using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
                        await ctx.Request.Body.CopyToAsync(stream,ctx.RequestAborted);
                        if(stream.Length!=n)return Results.BadRequest();
                    }
                    File.Move(tmp,target,false);
                    return Results.Ok();
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
            }finally{Interlocked.Exchange(ref busy,0);}
        });
        if(mode=="clipboard")app.MapPost("/clip/{action}",async Task<IResult> (string action,HttpContext ctx)=>{
            if(action is not ("read" or "write") || ctx.Request.ContentLength is null or >32768 || Interlocked.Exchange(ref busy,1)!=0)return Results.BadRequest();
            try{
                using var reader=new StreamReader(ctx.Request.Body);
                var value=await reader.ReadToEndAsync(ctx.RequestAborted);
                if(value.Length>8192 || action=="write" && value.Length==0)return Results.BadRequest();
                var response=await confirm(action,value);
                return response==null?Results.StatusCode(403):Results.Text(response);
            }finally{Interlocked.Exchange(ref busy,0);}
        });
        if(mode=="dashboard" && snapshot!=null)app.MapGet("/status",()=>Results.Text(snapshot()));
        if(audioEnabled)app.MapGet("/audio",IResult ()=>{
            // Explicitly selected local file only; standard range support, same cookie guard.
            // No path or URL is accepted from a remote client.
            try{return Results.Stream(audio!.OpenRange(),audio.ContentType,enableRangeProcessing:true);}
            catch(Exception e) when(e is IOException or ObjectDisposedException or UnauthorizedAccessException){return Results.NotFound();}
        });
        if(mode=="remote")app.MapPost("/control/{id:int}",async Task<IResult> (int id)=>{
            if(id<1||id>6)return Results.BadRequest();
            return await Bus.Send((ActionCode)id)?Results.Ok():Results.Conflict();
        });
        return app;
    }
}