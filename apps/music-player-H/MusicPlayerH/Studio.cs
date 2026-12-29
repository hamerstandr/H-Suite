using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LibVLCSharp.Shared;
using MusicPlayerH.Services;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Cryptography;

namespace MusicPlayerH;
public sealed class Studio : Window
{
    readonly MainViewModel model;
    readonly TextBox info = new(){IsReadOnly=true, FlowDirection=FlowDirection.LeftToRight, TextWrapping=TextWrapping.Wrap,Padding=new Thickness(10)};
    readonly Button share = new(){Content="اشتراک آهنگ جاری برای ۳۰ دقیقه",Padding=new Thickness(10)};
    readonly List<Slider> bandControls = new();
    readonly CancellationTokenSource life = new();
    WebApplication? host;
    public Studio(MainViewModel vm)
    {
        model=vm;
        Title="استودیوی صدا";
        Width=520; Height=420; MinWidth=390; MinHeight=330; ResizeMode=ResizeMode.CanResizeWithGrip; FlowDirection=model.UiFlowDirection; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        H.UI.Glass.Attach(this,true);
        var panel=new StackPanel{Margin=new Thickness(16)};
        Content=new ScrollViewer{Content=panel, VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var heading = new DockPanel { LastChildFill=true, Margin=new Thickness(0,0,0,8) };
        var icon = new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/player.png")), Width=38, Height=38, Margin=new Thickness(0,0,10,0) };
        DockPanel.SetDock(icon,Dock.Left); heading.Children.Add(icon);
        heading.Children.Add(new TextBlock{Text=Title,FontSize=21,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
        panel.Children.Add(heading);
        share.Style=(Style)Application.Current.FindResource("ModernButton");
        share.Margin=new Thickness(0,5,0,8);
        info.Background=new SolidColorBrush(Color.FromRgb(28,48,70)); info.Foreground=Brushes.White;
        info.BorderBrush=new SolidColorBrush(Color.FromRgb(105,155,182));
        void Label(string s)=>panel.Children.Add(new TextBlock{Text=s,Foreground=Brushes.White,Margin=new Thickness(0,12,0,10),FontSize=16,TextWrapping=TextWrapping.Wrap});
        Label("تنظیم فرکانس‌های صدا (±۱۲ دسی‌بل)");
        var bands=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center,FlowDirection=FlowDirection.LeftToRight};
        panel.Children.Add(bands);
        string[] names={"60","170","310","600","1k","3k","6k","12k","14k","16k"};
        for(uint i=0;i<10;i++){
            uint band=i;
            var col=new StackPanel{Width=46};
            var slider=new Slider{Orientation=Orientation.Vertical,Minimum=-12,Maximum=12,Height=118,Width=28,Value=model.EqualizerBands[band],Style=null,VerticalAlignment=VerticalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(slider,names[i]+" Hz");
            slider.ValueChanged+=(_,_)=>{model.EqualizerBands[band]=(float)slider.Value;model.ApplyEqualizer();}; bandControls.Add(slider);
            col.Children.Add(slider);
            col.Children.Add(new TextBlock{Text=names[i],Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center});
            bands.Children.Add(col);
        }
        Label("گوشی: فقط فایل صوتی انتخاب‌شده به اشتراک گذاشته می‌شود");
        var reset = new Button { Content="بازنشانی اکولایزر", Margin=new Thickness(0,8,0,8), Style=(Style)Application.Current.FindResource("ModernButton") };
        reset.Click+=(_,_)=>{foreach(var control in bandControls)control.Value=0;};
        panel.Children.Add(reset);
        var import = new Button { Content="افزودن فایل به پخش‌کننده", Command=model.AddFilesCommand, Margin=new Thickness(0,0,0,8), Style=(Style)Application.Current.FindResource("ModernButton") };
        panel.Children.Add(import);
        panel.Children.Add(share); panel.Children.Add(info);
        share.Click+=async(_,_)=>{
            share.IsEnabled=false;
            try { if(host==null) await Start(); else await Stop(); }
            catch(Exception e){await Stop();info.Text=e.Message;}
            finally {share.IsEnabled=true;}
        };
        System.ComponentModel.PropertyChangedEventHandler change=async(_,e)=>{if(e.PropertyName==nameof(model.CurrentTrack) && host!=null)await Stop();};
        model.PropertyChanged+=change;
        Closed+=async(_,_)=>{model.PropertyChanged-=change;life.Cancel();await Stop();};
    }

    async Task Start()
    {
        var path=model.CurrentTrack?.FilePath;
        if(!File.Exists(path)) throw new InvalidOperationException("ابتدا یک فایل صوتی از رایانه انتخاب کنید.");
        string type=Path.GetExtension(path).ToLowerInvariant() switch {
            ".mp3"=>"audio/mpeg",".wav"=>"audio/wav",".flac"=>"audio/flac",".ogg"=>"audio/ogg",
            ".m4a"=>"audio/mp4",_=>throw new InvalidOperationException("از قالب MP3، WAV، FLAC، M4A یا OGG استفاده کنید.")
        };
        string code=Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        string session=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        string page=await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,"mobile.html"),life.Token);
        var address=Environment.GetEnvironmentVariable("HSUITE_LAN_IP");
        var fingerprint=Environment.GetEnvironmentVariable("HSUITE_TLS_CERT");
        IPAddress? lan=null;
        System.Security.Cryptography.X509Certificates.X509Certificate2? cert=null;
        if(!string.IsNullOrEmpty(address))
        {
            lan=IPAddress.Parse(address);
            var b=lan.GetAddressBytes();
            if(b.Length!=4 || !(b[0]==10 || b[0]==192 && b[1]==168 || b[0]==172 && b[1]>=16 && b[1]<=31))
                throw new InvalidOperationException("نشانی خصوصی IPv4 شبکه محلی را وارد کنید.");
            using var store=new System.Security.Cryptography.X509Certificates.X509Store(System.Security.Cryptography.X509Certificates.StoreName.My,
                System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser);
            store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadOnly);
            cert=store.Certificates.Cast<System.Security.Cryptography.X509Certificates.X509Certificate2>().FirstOrDefault(c=>
                c.HasPrivateKey && c.NotAfter>DateTime.Now && c.NotBefore<DateTime.Now &&
                string.Equals(c.Thumbprint,fingerprint,StringComparison.OrdinalIgnoreCase));
            if(cert==null)throw new InvalidOperationException("شناسه گواهی HTTPS سرور را در HSUITE_TLS_CERT تنظیم کنید.");
        }
        var app=AudioEndpoint.Create(path,type,page,code,session,lan,cert);
        host=app;
        await app.StartAsync(life.Token);
        share.Content="پایان اشتراک";
        info.Text=(lan==null?"واسط امن خصوصی: http://127.0.0.1:17483":"https://"+lan+":17483/")+"\nکد اتصال: "+code;
        _=Expire(app);
    }
    async Task Expire(WebApplication app)
    {
        try{await Task.Delay(TimeSpan.FromMinutes(30),life.Token); if(host==app) await Stop();}
        catch(OperationCanceledException){}
    }
    async Task Stop()
    {
        var app=host; host=null; info.Clear();share.Content="اشتراک آهنگ جاری برای ۳۰ دقیقه";
        if(app!=null){
            using var timeout=new CancellationTokenSource(1000);
            try{await app.StopAsync(timeout.Token);}catch(OperationCanceledException){}
            await app.DisposeAsync();
        }
    }
}