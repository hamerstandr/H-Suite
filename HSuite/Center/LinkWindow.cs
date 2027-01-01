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
using System.Windows.Controls.Primitives;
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
    readonly TextBox url=new(){Padding=new Thickness(10),FlowDirection=FlowDirection.LeftToRight};
    readonly TextBlock status=new(){Text="آمادهٔ شروع، مجوزها را بررسی کنید.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,14)};
    readonly Image qr=new(){Visibility=Visibility.Collapsed,Height=240,Width=240,Stretch=System.Windows.Media.Stretch.Uniform};
    readonly Button start=new(){Content="شروع نشست خصوصی",Padding=new Thickness(12)};
    readonly CancellationTokenSource life=new();
    static readonly AsyncLocal<CancellationToken> requestCancellation=new();
    internal static CancellationToken CurrentRequestCancellation=>requestCancellation.Value;
    X509Certificate2? nativeCertificate;
    SharedAudio[] sharedPlaylist=Array.Empty<SharedAudio>();
    ReconnectGrant? reconnectGrant;
    readonly RadioButton granularDownloads=new(){GroupName="DownloadApprovalMode",IsChecked=true,Content="۱. تأیید هر عملیات در رایانه (پیش‌فرض)",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly RadioButton phoneDownloads=new(){GroupName="DownloadApprovalMode",Content="۲. کنترل کامل مرکز دانلود با گوشی مورد اعتماد (اختیاری)",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox phoneFiles=new(){Content="انتقال مستقیم فایل فقط در پوشه‌های اختصاصی (اختیاری)",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox phoneClipboard=new(){Content="کنترل مستقیم متن کلیپ‌بورد با درخواست دستی همین گوشی (اختیاری)",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox rememberReconnect=new(){Content="اتصال مجدد این گوشی بدون تأیید رایانه (اختیاری)",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox allowDownloadCenter=new(){Content="مرکز دانلود گوشی؛ نمایش صف و عملیات مجاز",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox allowPlaylist=new(){
        Content="اشتراک فهرست پخش Music Player H با گوشی",
        Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)
    };
    readonly Button nativeStart=new(){Content="جفت‌سازی امن اندروید",Padding=new Thickness(12)};
    readonly TextBox nativeCode=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Visibility=Visibility.Collapsed};
    readonly TextBox manualDetails=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Visibility=Visibility.Collapsed,FlowDirection=FlowDirection.LeftToRight,Padding=new Thickness(10)};
    LanDiscovery? discovery;
    WebApplication? server;
    readonly string mode;
    string dropDirection="receive";
    string[] dropSelected=Array.Empty<string>();
    string[] remoteSelected=Array.Empty<string>();
    readonly CheckBox allowRemoteClipboard=new(){Content="اشتراک متن و کلیپ‌بورد در نشست اندروید",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox allowRemoteFiles=new(){Content="اجازهٔ ارسال و دریافت فایل در نشست اندروید",Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly Button clearRemoteFiles=new(){Content="پاک کردن فایل‌های منتخب",Padding=new Thickness(10)};
    readonly TextBlock remoteSelection=new(){Text="فایلی برای ارسال انتخاب نشده است.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,9)};
    ReceivePreferences receivePreferences;
    readonly InlineApprovalPane approval=new();
    readonly StackPanel trustedPanel=new(){Visibility=Visibility.Collapsed};
    readonly TabControl remoteTabs=new();
    readonly CheckBox allowLocalNetwork=new(){Content="شروع روی شبکهٔ محلی مطمئن (نشست خصوصی ۱۵ دقیقه‌ای)",IsChecked=true,Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly CheckBox allowCompletedSnapshot=new(){Content="نمایش فقط نام و حجم حداکثر ۴۸ دانلود کامل؛ دریافت هر فایل نیازمند تأیید جداگانه است",IsChecked=true,Foreground=CenterChrome.Text,Margin=new Thickness(0,8,0,8)};
    readonly TextBlock scopeSummary=new(){TextWrapping=TextWrapping.Wrap,Foreground=CenterChrome.Muted,Margin=new Thickness(0,6,0,10)};
    readonly bool layoutOnly;
    bool sharingEditable=true;
    internal TabControl WizardTabs=>remoteTabs;
    internal InlineApprovalPane WizardApproval=>approval;
    internal CheckBox NetworkScopeSwitch=>allowLocalNetwork;
    internal CheckBox CompletedSnapshotSwitch=>allowCompletedSnapshot;
    internal string ScopeSummaryText=>scopeSummary.Text;
    internal bool DefaultReadOnlyScopesOn=>allowLocalNetwork.IsChecked==true&&allowCompletedSnapshot.IsChecked==true;
    internal bool OptionalPermissionsOff=>new ToggleButton[]{allowRemoteFiles,allowRemoteClipboard,allowPlaylist,allowDownloadCenter,rememberReconnect,phoneDownloads,phoneClipboard,phoneFiles}.All(x=>x.IsChecked!=true);
    readonly Button sendAction=new(){Content="ارسال",Padding=new Thickness(10)};
    readonly Button receiveAction=new(){Content="دریافت",Padding=new Thickness(10)};
    readonly TextBlock dropChoice=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,9)};
    readonly TextBlock transferLabel=new(){Text="آمادهٔ انتقال",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,4)};
    readonly ProgressBar transferBar=new(){Height=14,Minimum=0,Maximum=100,Value=0,Background=CenterChrome.Surface,Foreground=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51,183,167)),BorderBrush=CenterChrome.Rim};
    int transferGeneration;
    readonly Func<string>? summary;
    public LinkWindow(string name,Func<string>? snapshot=null):this(name,snapshot,false){}
    internal LinkWindow(string name,Func<string>? snapshot,bool layoutOnly){
        this.layoutOnly=layoutOnly;receivePreferences=layoutOnly?new ReceivePreferences(@"C:\QA\Received",true):ReceivePreferences.Load();
        summary=snapshot;
        mode=name;
        Title=name switch{"dashboard"=>"داشبورد گوشی","drop"=>"انتقال فایل","remote"=>"کنترل و اشتراک رسانه","clipboard"=>"اشتراک متن","gallery"=>"نگارخانه",_=>"H Suite"};
        Width=name=="remote"?680:555;Height=755;
        MinWidth=420;MinHeight=485;
        CenterChrome.Window(this,name=="dashboard"?"server":name);
        IconKit.Track(start,"link");IconKit.Track(nativeStart,"phone");
        var shell=new DockPanel{Margin=new Thickness(12),LastChildFill=true};
        Content=shell;
        var top=new StackPanel();
        top.Children.Add(CenterChrome.Heading(name=="dashboard"?"server":name,Title,23));
        top.Children.Add(new TextBlock{Text="ارتباط خصوصی و رمزنگاری‌شده • نشست ۱۵ دقیقه‌ای",Foreground=CenterChrome.Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,8)});
        var brief=new TextBlock{TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,MaxHeight=55,Foreground=CenterChrome.Muted};
        brief.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Text"){Source=status});
        top.Children.Add(brief);top.Children.Add(approval);
        DockPanel.SetDock(top,Dock.Top);shell.Children.Add(top);
        var panel=new StackPanel{Margin=new Thickness(6)};
        var services=mode=="remote"?new StackPanel{Margin=new Thickness(6)}:panel;
        var permissions=mode=="remote"?new StackPanel{Margin=new Thickness(6)}:panel;
        var settings=mode=="remote"?new StackPanel{Margin=new Thickness(6)}:panel;
        var activity=mode=="remote"?new StackPanel{Margin=new Thickness(6)}:panel;
        ScrollViewer Scroll(StackPanel body)=>new(){Content=CenterChrome.Card(body),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        if(mode=="remote"){
            void Page(string title,StackPanel body){remoteTabs.Items.Add(new TabItem{Header=title,Content=Scroll(body)});}
            Page("اتصال",panel);Page("خدمات",services);Page("مجوزها",permissions);Page("تنظیمات",settings);Page("وضعیت",activity);
            remoteTabs.SelectedIndex=0;shell.Children.Add(remoteTabs);
            services.Children.Add(CenterChrome.Heading("remote","خدمات گوشی",20));
            services.Children.Add(new TextBlock{Text="کنترل پخش رایانه و صف دانلود پس از اتصال فعال است؛ خدمات دلخواه را در مجوزها انتخاب کنید. فایل و فهرست پخش فقط در همین نشست به اشتراک گذاشته می‌شوند.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,10)});
            permissions.Children.Add(CenterChrome.Heading("lock","انتخاب خدمات و مجوزها",20));
            permissions.Children.Add(new TextBlock{Text="دو گزینهٔ شبکهٔ محلی و نمایش نام/حجم دانلود کامل روشن‌اند؛ تمامی مجوزهای حساس و اعتماد پیش‌فرض خاموش‌اند. انتخاب‌ها را بررسی کنید و سپس از صفحهٔ اتصال نشست را آغاز کنید.",TextWrapping=TextWrapping.Wrap});
            panel.Children.Add(scopeSummary);permissions.Children.Add(allowLocalNetwork);permissions.Children.Add(allowCompletedSnapshot);
            settings.Children.Add(CenterChrome.Heading("settings","تنظیمات دریافت",20));
            activity.Children.Add(CenterChrome.Heading("desktop","وضعیت ارتباط و انتقال",20));
        }else shell.Children.Add(Scroll(panel));
        url.Text=layoutOnly?"https://192.0.2.10:17484/":Environment.GetEnvironmentVariable("HSUITE_URL")??("https://"+(Environment.GetEnvironmentVariable("HSUITE_LAN_IP")??"localhost")+":17484/");
        TextBlock Step(string caption)=>new(){Text=caption,FontSize=15,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,6),TextWrapping=TextWrapping.Wrap};
        if(mode=="drop"){
            IconKit.Track(sendAction,"drop");IconKit.Track(receiveAction,"downloads");
            var choices=new Grid{Margin=new Thickness(0,4,0,5)};
            choices.ColumnDefinitions.Add(new ColumnDefinition());choices.ColumnDefinitions.Add(new ColumnDefinition());
            choices.Children.Add(sendAction);Grid.SetColumn(receiveAction,1);choices.Children.Add(receiveAction);
            panel.Children.Add(Step("چه کاری می‌خواهید انجام دهید؟"));panel.Children.Add(choices);panel.Children.Add(dropChoice);
            dropChoice.Text="دریافت از گوشی • برای ارسال، فایل‌ها را انتخاب کنید.";
            sendAction.Click+=(_,_)=>{
                if(server!=null)return;
                var pick=new Microsoft.Win32.OpenFileDialog{Multiselect=true,CheckFileExists=true,Filter="همهٔ فایل‌ها|*.*",Title="انتخاب فایل‌های ارسال"};
                if(pick.ShowDialog(this)!=true)return;
                var selected=RemoteTransfer.Selected(pick.FileNames);
                if(selected.Length==0){dropChoice.Text="فایل قابل ارسال پیدا نشد.";return;}
                dropSelected=selected.Select(f=>f.LocalPath).ToArray();dropDirection="send";
                dropChoice.Text=$"ارسال به گوشی • {dropSelected.Length} فایل منتخب؛ اکنون روش اتصال را انتخاب کنید.";
            };
            receiveAction.Click+=(_,_)=>{if(server!=null)return;dropDirection="receive";dropSelected=Array.Empty<string>();dropChoice.Text="دریافت از گوشی • هر فایل پیش از ذخیره تأیید می‌شود.";};
        }
        if(mode=="remote"){
            permissions.Children.Add(Step("اشتراک فایل و متن"));
            permissions.Children.Add(allowRemoteFiles);
            permissions.Children.Add(allowRemoteClipboard);
            permissions.Children.Add(new TextBlock{Text="متن فقط با درخواست مستقیم و تأیید هر بار در رایانه مبادله می‌شود؛ هیچ پایش خودکار کلیپ‌بوردی انجام نمی‌شود.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
            var fileActions=new StackPanel();
            services.Children.Add(fileActions);
            sendAction.Content="انتخاب فایل برای ارسال به گوشی";
            IconKit.Track(sendAction,"drop");
            fileActions.Children.Add(sendAction);
            fileActions.Children.Add(clearRemoteFiles);
            fileActions.Children.Add(remoteSelection);
            fileActions.IsEnabled=false;
            allowRemoteFiles.Checked+=(_,_)=>fileActions.IsEnabled=true;
            allowRemoteFiles.Unchecked+=(_,_)=>fileActions.IsEnabled=false;
            sendAction.Click+=(_,_)=>{
                var pick=new Microsoft.Win32.OpenFileDialog{Multiselect=true,CheckFileExists=true,Filter="همهٔ فایل‌ها|*.*",Title="انتخاب فایل‌های ارسال به گوشی"};
                if(pick.ShowDialog(this)!=true)return;
                remoteSelected=RemoteTransfer.Selected(pick.FileNames).Select(f=>f.LocalPath).ToArray();
                UpdateRemoteSelection();
            };
            clearRemoteFiles.Click+=(_,_)=>{remoteSelected=Array.Empty<string>();UpdateRemoteSelection();};
        }
        if(mode is "drop" or "remote"){
            var settingsBody=new StackPanel{Margin=new Thickness(6)};
            var folder=new TextBox{Text=receivePreferences.Folder,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,FlowDirection=FlowDirection.LeftToRight,Padding=new Thickness(8)};
            var ask=new CheckBox{Content="برای نام فایل و محل ذخیره از من بپرس",Foreground=CenterChrome.Text,IsChecked=receivePreferences.AskName,Margin=new Thickness(0,8,0,8)};
            var browse=new Button{Content="انتخاب پوشهٔ پیش‌فرض",Padding=new Thickness(8)};
            var save=new Button{Content="ذخیرهٔ تنظیمات دریافت",Padding=new Thickness(8)};
            settingsBody.Children.Add(new TextBlock{Text="محل پیش‌فرض دریافت",TextWrapping=TextWrapping.Wrap});settingsBody.Children.Add(folder);
            settingsBody.Children.Add(browse);settingsBody.Children.Add(ask);settingsBody.Children.Add(save);
            settingsBody.Children.Add(new TextBlock{Text="با خاموش‌کردن پرسش نام، نام اصلی محفوظ می‌ماند و تأیید دریافت همچنان لازم است. فایل هم‌نام با شماره ذخیره می‌شود.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)});
            browse.Click+=(_,_)=>{var pick=new Microsoft.Win32.OpenFolderDialog{Title="پوشهٔ پیش‌فرض فایل دریافتی"};if(Directory.Exists(folder.Text))pick.InitialDirectory=folder.Text;if(pick.ShowDialog(this)==true){if(ReceiveFiles.SafeDirectory(pick.FolderName,true))folder.Text=pick.FolderName;else status.Text="پوشهٔ محلی معمولی را انتخاب کنید.";}};
            var saved=new TextBlock{TextWrapping=TextWrapping.Wrap};
            settingsBody.Children.Add(saved);
            save.Click+=(_,_)=>{try{var next=new ReceivePreferences(folder.Text,ask.IsChecked!=false);next.Save();receivePreferences=next;saved.Text="تنظیمات دریافت ذخیره شد.";}catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){saved.Text="ذخیرهٔ تنظیمات ممکن نشد؛ پوشهٔ محلی را بررسی کنید.";}};
            if(mode=="remote")settings.Children.Add(settingsBody);else panel.Children.Add(new Expander{Header="تنظیمات دریافت",Foreground=CenterChrome.Text,Content=settingsBody,IsExpanded=false,Margin=new Thickness(0,5,0,8)});
        }
        if(mode is "drop" or "remote"){
            activity.Children.Add(transferLabel);activity.Children.Add(transferBar);
        }
        panel.Children.Add(Step("مرحله ۱ • شبکهٔ مطمئن و نشانی رایانه"));
        panel.Children.Add(url);
        panel.Children.Add(Step("مرحله ۲ • انتخاب روش اتصال"));
        var manageTrust=new Button{Content="گوشی‌های مورد اعتماد"};
        manageTrust.Click+=(_,_)=>ManageTrustedPhones();
        permissions.Children.Add(manageTrust);permissions.Children.Add(trustedPanel);
        if(mode=="remote"){permissions.Children.Add(allowPlaylist);permissions.Children.Add(allowDownloadCenter);permissions.Children.Add(rememberReconnect);
            permissions.Children.Add(new TextBlock{Text="شیوهٔ تأیید مرکز دانلود",Foreground=CenterChrome.Text,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
            permissions.Children.Add(granularDownloads);permissions.Children.Add(phoneDownloads);permissions.Children.Add(phoneClipboard);permissions.Children.Add(phoneFiles);
            permissions.Children.Add(new TextBlock{Text="اشتراک فایل‌های منتخب و فهرست پخش فقط نشست یک‌باره است. با اعتماد ماندگار، این گزینه‌ها غیرفعال می‌شوند.",Foreground=CenterChrome.Muted,TextWrapping=TextWrapping.Wrap});
            phoneDownloads.IsEnabled=false;granularDownloads.IsEnabled=false;phoneClipboard.IsEnabled=false;phoneFiles.IsEnabled=false;
            allowLocalNetwork.Style=SwitchStyle();allowCompletedSnapshot.Style=SwitchStyle();
            foreach(var check in new ToggleButton[]{allowLocalNetwork,allowRemoteFiles,allowRemoteClipboard,allowPlaylist,allowDownloadCenter,allowCompletedSnapshot,rememberReconnect,granularDownloads,phoneDownloads,phoneClipboard,phoneFiles})if(check.Content is string label){check.Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap};check.HorizontalContentAlignment=HorizontalAlignment.Stretch;}
            void MatchScope(){bool reusable=rememberReconnect.IsChecked==true;if(reusable){allowRemoteFiles.IsChecked=false;allowPlaylist.IsChecked=false;allowCompletedSnapshot.IsChecked=false;}allowRemoteFiles.IsEnabled=sharingEditable&&!reusable;allowPlaylist.IsEnabled=sharingEditable&&!reusable;allowCompletedSnapshot.IsEnabled=sharingEditable&&!reusable;phoneDownloads.IsEnabled=sharingEditable&&reusable&&allowDownloadCenter.IsChecked==true;granularDownloads.IsEnabled=sharingEditable&&allowDownloadCenter.IsChecked==true;if(!reusable||allowDownloadCenter.IsChecked!=true)granularDownloads.IsChecked=true;phoneClipboard.IsEnabled=sharingEditable&&reusable&&allowRemoteClipboard.IsChecked==true;if(!reusable||allowRemoteClipboard.IsChecked!=true)phoneClipboard.IsChecked=false;phoneFiles.IsEnabled=sharingEditable&&reusable;if(!reusable)phoneFiles.IsChecked=false;}
            rememberReconnect.Checked+=(_,_)=>MatchScope();rememberReconnect.Unchecked+=(_,_)=>MatchScope();allowDownloadCenter.Checked+=(_,_)=>MatchScope();allowDownloadCenter.Unchecked+=(_,_)=>MatchScope();allowRemoteClipboard.Checked+=(_,_)=>MatchScope();allowRemoteClipboard.Unchecked+=(_,_)=>MatchScope();
            void ScopeSummary(){string On(bool enabled)=>enabled?"روشن":"خاموش";scopeSummary.Text="پیش از شروع: شبکهٔ محلی "+On(allowLocalNetwork.IsChecked==true)+" • نام/حجم دانلود کامل "+On(allowCompletedSnapshot.IsChecked==true)+"\nفایل "+On(allowRemoteFiles.IsChecked==true)+" • متن "+On(allowRemoteClipboard.IsChecked==true)+" • موسیقی "+On(allowPlaylist.IsChecked==true)+" • مرکز دانلود "+On(allowDownloadCenter.IsChecked==true)+" • اعتماد "+On(rememberReconnect.IsChecked==true)+" • شیوهٔ تأیید "+(phoneDownloads.IsChecked==true?"کنترل کامل مرکز دانلود":"هر عملیات در رایانه")+"\nفقط مرکز دانلود در حالت کامل؛ دسترسی‌های دیگر جداگانه تأیید می‌شوند.";}
            foreach(var check in new ToggleButton[]{allowLocalNetwork,allowRemoteFiles,allowRemoteClipboard,allowPlaylist,allowDownloadCenter,allowCompletedSnapshot,rememberReconnect,granularDownloads,phoneDownloads,phoneClipboard,phoneFiles}){check.Checked+=(_,_)=>ScopeSummary();check.Unchecked+=(_,_)=>ScopeSummary();}ScopeSummary();
            permissions.Children.Add(new TextBlock{Text="حالت کامل فقط پس از تأیید یک‌بارهٔ همان گوشی و در شبکهٔ خصوصی: شروع، توقف/ادامه، دریافت/پخش، تغییر نام، حذف سابقه و انتقال به سطل بازیافت فقط با اقدام صریح گوشی. حذف دائمی و مسیر دلخواه مجاز نیست. کلیپ‌بورد، فایل‌های منتخب و سایر مجوزها جداگانه می‌مانند. تغییر حالت یا لغو از «گوشی‌های مورد اعتماد».",TextWrapping=TextWrapping.Wrap});}
        panel.Children.Add(nativeStart);panel.Children.Add(start);
        panel.Children.Add(Step("مرحله ۳ • اسکن، ورود دستی یا یافتن خودکار در گوشی"));
        activity.Children.Add(status);panel.Children.Add(qr);panel.Children.Add(nativeCode);panel.Children.Add(manualDetails);
        nativeStart.Click+=async(_,_)=>{
            nativeStart.IsEnabled=false;start.IsEnabled=false;SetSharingEditable(false);
            try{if(server!=null){if(reconnectGrant!=null)ReconnectGrant.Revoke();await Stop();}else await Launch(true);}
            catch(Exception e){await Stop();status.Text=FriendlyError(e);}
            finally{nativeStart.IsEnabled=true;start.IsEnabled=true;SetSharingEditable(server==null);}
        };
        start.Click+=async(_,_)=>{
            start.IsEnabled=false;nativeStart.IsEnabled=false;SetSharingEditable(false);
            try{if(server!=null){if(reconnectGrant!=null)ReconnectGrant.Revoke();await Stop();}else await Launch();}
            catch(Exception e){await Stop();status.Text=FriendlyError(e);}
            finally{start.IsEnabled=true;nativeStart.IsEnabled=true;SetSharingEditable(server==null);}
        };
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape&&approval.Pending){approval.Cancel();e.Handled=true;}};
        Closed+=async(_,_)=>{approval.Cancel();life.Cancel();if(!layoutOnly)await Stop();};
    }
    static Style SwitchStyle(){
        var style=new Style(typeof(CheckBox));
        style.Setters.Add(new Setter(Control.ForegroundProperty,CenterChrome.Text));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,42d));
        var grid=new FrameworkElementFactory(typeof(DockPanel));
        var track=new FrameworkElementFactory(typeof(Border),"Track");track.SetValue(DockPanel.DockProperty,Dock.Right);track.SetValue(FrameworkElement.WidthProperty,46d);track.SetValue(FrameworkElement.HeightProperty,25d);track.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);track.SetValue(FrameworkElement.MarginProperty,new Thickness(5));track.SetValue(Border.CornerRadiusProperty,new CornerRadius(13));track.SetValue(Border.BackgroundProperty,(System.Windows.Media.Brush)System.Windows.Media.Brushes.SlateGray);
        var knob=new FrameworkElementFactory(typeof(System.Windows.Shapes.Ellipse),"Knob");knob.SetValue(FrameworkElement.WidthProperty,19d);knob.SetValue(FrameworkElement.HeightProperty,19d);knob.SetValue(FrameworkElement.MarginProperty,new Thickness(3));knob.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);knob.SetValue(System.Windows.Shapes.Shape.FillProperty,System.Windows.Media.Brushes.White);track.AppendChild(knob);grid.AppendChild(track);
        var label=new FrameworkElementFactory(typeof(ContentPresenter));label.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(ContentControl.ContentProperty));label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);grid.AppendChild(label);
        var template=new ControlTemplate(typeof(CheckBox)){VisualTree=grid};
        var checkedState=new Trigger{Property=System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Value=true};checkedState.Setters.Add(new Setter(Border.BackgroundProperty,SystemParameters.HighContrast?SystemColors.HighlightBrush:new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(21,119,98)),"Track"));checkedState.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Right,"Knob"));template.Triggers.Add(checkedState);
        var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.55));template.Triggers.Add(disabled);
        var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,SystemColors.HighlightBrush,"Track"));focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Track"));template.Triggers.Add(focus);
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    internal static void StartRemembered(Window owner){
        if(ReconnectGrant.Load()?.Active()!=true)return;
        // A separately launched Remote and the remembered Remote share the same gate.
        var instance=H.Core.SingleInstance.TryEnter("center-remote",signalExisting:false);
        if(instance==null)return;
        LinkWindow? window=null;
        EventHandler? closeRemote=null;
        try
        {
            window=new LinkWindow("remote"){ShowActivated=false,WindowState=WindowState.Minimized};
            closeRemote=(_,_)=>window.Close();
            owner.Closed+=closeRemote;
            window.Closed+=(_,_)=>{owner.Closed-=closeRemote;instance.Dispose();};
            instance.Listen(()=>window.Dispatcher.BeginInvoke(new Action(()=>H.UI.WindowActivation.Show(window))));
            window.Show();
            _=window.RestoreRemembered();
        }
        catch(Exception ex){
            if(closeRemote!=null)owner.Closed-=closeRemote;
            try{window?.Close();}catch(InvalidOperationException){}
            instance.Dispose();
            System.Diagnostics.Trace.TraceWarning("Remembered Remote window unavailable: "+ex.GetType().Name);
        }
    }
    async Task RestoreRemembered(){try{await Launch(true,true);}catch(Exception e){await Stop();status.Text=FriendlyError(e);}}
    void UpdateRemoteSelection(){
        remoteSelection.Text=remoteSelected.Length==0?"فایلی برای ارسال انتخاب نشده است.":
            $"{remoteSelected.Length} فایل برای ارسال در نشست اندروید انتخاب شده است.";
    }
    void SetSharingEditable(bool enabled){
        allowLocalNetwork.IsEnabled=enabled;
        sharingEditable=enabled;
        sendAction.IsEnabled=enabled;
        receiveAction.IsEnabled=enabled;
        allowRemoteFiles.IsEnabled=enabled&&rememberReconnect.IsChecked!=true;
        phoneFiles.IsEnabled=enabled&&rememberReconnect.IsChecked==true;allowRemoteClipboard.IsEnabled=enabled;phoneClipboard.IsEnabled=enabled&&rememberReconnect.IsChecked==true&&allowRemoteClipboard.IsChecked==true;
        allowPlaylist.IsEnabled=enabled&&rememberReconnect.IsChecked!=true;
        allowDownloadCenter.IsEnabled=enabled;rememberReconnect.IsEnabled=enabled;phoneDownloads.IsEnabled=enabled&&rememberReconnect.IsChecked==true&&allowDownloadCenter.IsChecked==true;granularDownloads.IsEnabled=enabled&&allowDownloadCenter.IsChecked==true;
        clearRemoteFiles.IsEnabled=enabled;allowCompletedSnapshot.IsEnabled=enabled&&rememberReconnect.IsChecked!=true;
    }
    async Task Launch(bool native=false,bool restore=false){
        if(mode=="remote"&&!restore&&allowLocalNetwork.IsChecked!=true){remoteTabs.SelectedIndex=2;status.Text="برای شروع، سوییچ شبکهٔ محلی مطمئن را روشن کنید.";return;}
        if(restore){
            reconnectGrant=ReconnectGrant.Load();
            if(reconnectGrant==null||!reconnectGrant.Active())return;
            rememberReconnect.IsChecked=true;allowDownloadCenter.IsChecked=reconnectGrant.Downloads;granularDownloads.IsChecked=!reconnectGrant.FullDownloadsApproved;phoneDownloads.IsChecked=reconnectGrant.FullDownloadsApproved&&reconnectGrant.Downloads;allowRemoteClipboard.IsChecked=reconnectGrant.Clipboard;phoneClipboard.IsChecked=reconnectGrant.Clipboard&&reconnectGrant.FullClipboardApproved;phoneFiles.IsChecked=reconnectGrant.FullFilesApproved;
            url.Text="https://"+reconnectGrant.Ip+":17484/";
        }else reconnectGrant=null;
        bool reusable=native&&mode=="remote"&&rememberReconnect.IsChecked==true;
        if(reusable&&!restore&&ReconnectGrant.Load()!=null)throw new InvalidOperationException("ابتدا اعتماد قبلی را در مدیریت گوشی‌ها لغو کنید.");
        if(native){
            var configured=Environment.GetEnvironmentVariable("HSUITE_LAN_IP");
            if(Uri.TryCreate(url.Text.Trim(),UriKind.Absolute,out var supplied) && IPAddress.TryParse(supplied.Host,out var parsed) && PrivateIPv4(parsed)) configured=parsed.ToString();
            var candidates=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && (n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType==NetworkInterfaceType.Ethernet)).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address).Where(PrivateIPv4).Distinct().ToArray();
            var chosen=candidates.FirstOrDefault(a=>a.ToString()==configured);
            if(chosen==null && candidates.Length==1)chosen=candidates[0];
            if(chosen==null)throw new InvalidOperationException("نشانی خصوصی IPv4 رایانه را مانند https://IP:17484/ وارد کنید؛ گوشی و رایانه باید در یک شبکهٔ مطمئن باشند.");
            url.Text="https://"+chosen+":17484/";
            if(mode=="remote"&&!restore&&allowLocalNetwork.IsChecked!=true)throw new InvalidOperationException("برای شروع، سوییچ شبکهٔ محلی مطمئن را در مجوزها روشن کنید.");
            if(mode!="remote"&&!restore&&!(await AskInline("شروع نشست خصوصی","نشست ۱۵ دقیقه‌ای روی "+chosen+" ایجاد شود؟ فقط در شبکهٔ محلی مطمئن استفاده کنید؛ فایروال تغییر نمی‌کند.",acceptText:"شروع نشست")).Approved){status.Text="شروع نشست لغو شد.";return;}
        }
        var address=new Uri(url.Text.Trim());
        if(address.Scheme!="https" || address.PathAndQuery!="/" || address.Fragment!="" || address.UserInfo!="")
            throw new InvalidOperationException("نشانی HTTPS خصوصی و بدون مسیر وارد کنید.");
        var launchWarnings=new System.Collections.Generic.List<string>();
        var files=Array.Empty<string>();
        bool remoteFilesEnabled=false;
        ManagedDownloadEntry[]? remoteDownloads=null;
        bool remoteDownloadCenterEnabled=false;
        if(native && mode=="remote"){
            remoteFilesEnabled=!reusable&&allowRemoteFiles.IsChecked==true;
            if(remoteFilesEnabled)files=remoteSelected;
            if(allowDownloadCenter.IsChecked==true){
                var result=await DownloadCenterPipe.SendAsync(new("list"),life.Token);
                remoteDownloadCenterEnabled=result is {Ok:true,Entries:not null};
                // A saved full approval preserves its existing service scope
                // during reconnect; the paired handset can request a restart.
                if(!remoteDownloadCenterEnabled&&restore&&reconnectGrant is {Downloads:true,FullDownloadsApproved:true} saved&&saved.Active())
                    remoteDownloadCenterEnabled=true;
                if(!remoteDownloadCenterEnabled&&!restore)launchWarnings.Add("مدیر دانلود یا سرور داخلی H Studio آماده نیست؛ مرکز دانلود در این نشست فعال نیست.");
            }
            if(!reusable&&!remoteDownloadCenterEnabled&&allowCompletedSnapshot.IsChecked==true){
                var downloaded=await ManagedDownloadPipe.ReadAsync(life.Token);
                if(downloaded==null)launchWarnings.Add("فهرست دانلود آماده نیست؛ این قابلیت در نشست فعال نیست.");
                else remoteDownloads=RemoteTransfer.Snapshot(downloaded);
            }
        }
        if(mode=="gallery"){
            var pick=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="تصاویر|*.jpg;*.jpeg;*.png;*.webp"};
            if(pick.ShowDialog(this)==true)files=pick.FileNames;else return;
        }
        if(mode=="drop"&&dropDirection=="send"){
            files=dropSelected;
            if(files.Length==0){dropChoice.Text="ابتدا فایل‌های ارسال را انتخاب کنید.";return;}
        }
        if(!reusable && native && mode=="remote" && allowPlaylist.IsChecked==true){
            var playlist=await ManagedDownloadPipe.ReadPlaylistAsync(life.Token);
            if(playlist==null)launchWarnings.Add("پخش‌کننده یا ارتباط محلی استودیو آماده نیست؛ اشتراک موسیقی در این نشست فعال نیست.");
            if(life.IsCancellationRequested)return;
            var tracks=new System.Collections.Generic.List<SharedAudio>();
            foreach(var entry in playlist ?? Array.Empty<ManagedDownloadEntry>()){
                try{
                    if(!RemoteTransfer.OrdinaryLocal(entry.LocalPath))continue;
                    var track=SharedAudio.Select(entry.LocalPath);
                    if(track.Length!=entry.Size || File.GetLastWriteTimeUtc(entry.LocalPath).Ticks!=entry.LastWriteUtcTicks)
                        track.Dispose();
                    else tracks.Add(track);
                }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){}
            }
            sharedPlaylist=tracks.ToArray();
        }
        var lan=Environment.GetEnvironmentVariable("HSUITE_LAN_IP");
        var ip=native?IPAddress.Parse(address.Host):string.IsNullOrEmpty(lan)?IPAddress.Loopback:IPAddress.Parse(lan);
        var bytes=ip.GetAddressBytes();
        X509Certificate2? cert=null;
        if(native){
            nativeCertificate=reusable?ReconnectGrant.Certificate(ip):CreateNativeCertificate(ip);cert=nativeCertificate;
        }else if(!ip.Equals(IPAddress.Loopback)){
            if(bytes.Length!=4 || !(bytes[0]==10 || bytes[0]==192&&bytes[1]==168 || bytes[0]==172&&bytes[1]>=16&&bytes[1]<=31))
                throw new InvalidOperationException("نشانی IPv4 خصوصی لازم است.");
            using var store=new X509Store(StoreName.My,StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);
            cert=store.Certificates.Cast<X509Certificate2>().FirstOrDefault(c=>c.HasPrivateKey&&c.NotBefore<DateTime.Now&&c.NotAfter>DateTime.Now&&
                string.Equals(c.Thumbprint,Environment.GetEnvironmentVariable("HSUITE_TLS_CERT"),StringComparison.OrdinalIgnoreCase));
            if(cert==null || address.Port!=17484)throw new InvalidOperationException("گواهی HTTPS و پورت 17484 تنظیم نشده است.");
        }else if(address.IsLoopback) throw new InvalidOperationException("برای اتصال از مرورگر، نشانی خصوصی و گواهی HTTPS معتبر تنظیم کنید؛ یا روش جفت‌سازی امن اندروید را انتخاب کنید.");
        var key=Token();
        var generation=++transferGeneration;
        bool directDownloads=reusable&&remoteDownloadCenterEnabled&&phoneDownloads.IsChecked==true;
        bool remoteClipboardEnabled=native&&mode=="remote"&&allowRemoteClipboard.IsChecked==true;
        bool directClipboard=reusable&&remoteClipboardEnabled&&phoneClipboard.IsChecked==true;
        bool directFiles=reusable&&phoneFiles.IsChecked==true;
        var app=Create(mode,files,key,ip,cert,Approve,summary,native?ConfirmNativePair:null,playlist:sharedPlaylist,remoteFilesEnabled:remoteFilesEnabled,completedDownloads:remoteDownloads,remoteClipboardEnabled:remoteClipboardEnabled,
            confirmNearby:native?ConfirmNearby:null,dropDirection:dropDirection,receiveApproval:ApproveUpload,progress:update=>PublishProgress(generation,update),remoteDownloadCenterEnabled:remoteDownloadCenterEnabled,
            reconnect:reusable?()=>reconnectGrant:null,
            trustedNotice:reusable?device=>Dispatcher.InvokeAsync(()=>NotifyTrusted(device)).Task:null,
            enroll:reusable&&!restore?async (mark,device,ct)=>{
                await StopDiscovery();
                return await Dispatcher.InvokeAsync(async ()=>{
                    var network=ReconnectGrant.NetworkAt(ip);
                    var current=server;
                    if(device==null||network==null||ct.IsCancellationRequested||current==null)return false;
                    string scopes=(remoteDownloadCenterEnabled?"مرکز دانلود نیز فعال است. "+(directDownloads?"کنترل کامل همین مرکز دانلود: شروع، توقف/ادامه، دریافت، پخش، تغییر نام، حذف سابقه و انتقال برگشت‌پذیر به سطل بازیافت فقط با تأیید گوشی. حذف دائمی و دسترسی به مسیر دلخواه مجاز نیست. اگر مدیر دانلود بسته باشد، درخواست فهرست همین گوشی می‌تواند فقط مدیر دانلود نصب‌شده را راه‌اندازی کند.":"حالت پیش‌فرض: هر عملیات نیازمند تأیید رایانه است."):"فقط فرمان رسانه و صف دانلودها.")+(remoteClipboardEnabled?"\nاشتراک کلیپ‌بورد با تأیید جداگانهٔ رایانه برای هر تبادل فعال است.":"\nکلیپ‌بورد غیرفعال است.");
                    if(directClipboard)scopes+="\nکنترل مستقیم کلیپ‌بورد: همین گوشی می‌تواند با درخواست دستی متن فعلی رایانه را (حداکثر ۸۱۹۲ نویسه) بخواند یا جایگزین کند، بدون درخواست دوباره از رایانه. متن ممکن است محرمانه باشد. همگام‌سازی خودکار وجود ندارد.";
                    if(directFiles)scopes+="\nانتقال مستقیم فایل با درخواست دستی همین گوشی، بدون تأیید مجدد؛ دریافت رایانه فقط "+TrustedFileExchange.Inbox+" و ارسال فقط از "+TrustedFileExchange.Outbox+". هیچ مسیر دیگر، حذف، جایگزینی یا مرور پوشه‌ای مجاز نیست.";
                    var decision=await AskInline("تأیید اعتماد ماندگار","نشان گوشی را با نشان زیر تطبیق دهید.\nشناسه: "+device[..16]+"\nآیا اتصال‌های بعدی فقط همین گوشی با دسترسی‌های مشخص زیر مجاز است؟\n"+scopes,ct,acceptText:"تأیید اعتماد به همین گوشی",comparisonMark:mark);
                    if(!decision.Approved||ct.IsCancellationRequested||life.IsCancellationRequested||!ReferenceEquals(current,server)||ReconnectGrant.NetworkAt(ip)!=network)return false;
                    try{if(directFiles&&!TrustedFileExchange.Prepare()){status.Text="پوشه‌های امن انتقال آماده نشدند.";return false;}var grant=new ReconnectGrant(device,ip.ToString(),network,remoteDownloadCenterEnabled,false,remoteClipboardEnabled,Guid.NewGuid().ToString("N"),FullDownloadsApproved:directDownloads,FullClipboardApproved:directClipboard,FullFilesApproved:directFiles);grant.Save();reconnectGrant=grant;return true;}
                    catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){status.Text="ذخیرهٔ اعتماد ممکن نشد؛ مجدداً تلاش کنید.";return false;}
                }).Task.Unwrap();
            }:null);
        server=app;
        await app.StartAsync(life.Token);
        if(life.IsCancellationRequested){await Stop();return;}
        SetSharingEditable(false);
        string qrPayload=native?"HSUITE1|"+ip+"|17484|"+cert!.GetCertHashString(HashAlgorithmName.SHA256)+"|"+key:address.AbsoluteUri+"#"+key;
        if(native){
            nativeCode.Text=qrPayload;nativeCode.Visibility=Visibility.Visible;
            manualDetails.Text="IP: "+ip+"\nپورت: 17484\nSHA-256: "+cert!.GetCertHashString(HashAlgorithmName.SHA256)+"\nکد: "+key;
            manualDetails.Visibility=Visibility.Visible;
            if(!restore)discovery=LanDiscovery.Start(ip,life.Token,cert!.GetCertHashString(HashAlgorithmName.SHA256));
        }
        using var data=QRCodeGenerator.GenerateQrCode(qrPayload,QRCodeGenerator.ECCLevel.M);
        using var image=new PngByteQRCode(data);
        using var stream=new MemoryStream(image.GetGraphic(8));
        var bitmap=new BitmapImage();
        bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();
        qr.Source=bitmap;qr.Visibility=Visibility.Visible;
        start.Content="قطع ارتباط";nativeStart.Content="قطع ارتباط اندروید";url.IsReadOnly=true;
        status.Text=native?"در گوشی «یافتن رایانه‌های نزدیک» را بزنید و این رایانه را انتخاب کنید. برای گوشی جدید نشان دو دستگاه را تطبیق دهید. اتصال گوشی مورد اعتماد فقط با اعلان انجام می‌شود.":"QR را فقط با گوشی خودتان اسکن کنید. برای لغو دسترسی این پنجره را ببندید.";
        if(native)status.Text+=discovery!=null?"\nنشانی این رایانه در اسکن خودکار قابل شناسایی است.":"\nاسکن خودکار در این شبکه در دسترس نیست؛ از QR یا ورود دستی استفاده کنید.";
        if(native && mode=="remote" && allowPlaylist.IsChecked==true)
            status.Text+=sharedPlaylist.Length>0?$"\n{sharedPlaylist.Length} آهنگ از فهرست پخش در این نشست در دسترس است.":
                "\nآهنگ قابل پخش پیدا نشد. در Music Player H فایل صوتی محلی به فهرست اضافه کنید و نشست تازه‌ای بسازید.";
        if(remoteClipboardEnabled)status.Text+="\nاشتراک متن با تأیید جداگانه فعال است.";
        if(remoteDownloadCenterEnabled)status.Text+="\nمرکز دانلود گوشی فعال است؛ شیوهٔ تأیید: "+(directDownloads?"کنترل کامل پس از ثبت و تأیید اعتماد":"هر عملیات در رایانه");
        if(remoteFilesEnabled)status.Text+="\nارسال و دریافت فایل با تأیید مقصد فعال است.";
        if(remoteDownloads!=null)status.Text+="\nدانلودهای کامل قابل نمایش: "+remoteDownloads.Length+"؛ هر دریافت با اجازهٔ رایانه.";
        if(launchWarnings.Count>0)status.Text+="\n"+string.Join("\n",launchWarnings);
        _=Expire(app);
    }
    static string FriendlyError(Exception e)=>e switch{
        UriFormatException=>"نشانی واردشده معتبر نیست.",
        InvalidOperationException when e.Message.Any(c=>c>=0x0600&&c<=0x06ff)=>e.Message,
        IOException=>"فایل یا ارتباط قابل دسترسی نیست؛ نشست را دوباره راه‌اندازی کنید.",
        UnauthorizedAccessException=>"دسترسی لازم برقرار نیست.",
        _=>"راه‌اندازی نشست انجام نشد؛ اتصال شبکه، نشانی و پورت را بررسی کنید."
    };
    internal static bool PrivateIPv4(IPAddress ip){var b=ip.GetAddressBytes();return b.Length==4 && (b[0]==10 || b[0]==192&&b[1]==168 || b[0]==172&&b[1]>=16&&b[1]<=31) && b[3]!=0 && b[3]!=255;}
    internal static X509Certificate2 CreateNativeCertificate(IPAddress ip){
        if(!PrivateIPv4(ip) && !ip.Equals(IPAddress.Loopback))throw new InvalidOperationException("نشانی IPv4 خصوصی لازم است.");
        using var rsa=RSA.Create(2048);
        using var generated=CreateCertificate(ip,rsa);
        byte[] pfx=generated.Export(X509ContentType.Pfx);
        try{return X509CertificateLoader.LoadPkcs12(pfx,null,X509KeyStorageFlags.UserKeySet);}finally{CryptographicOperations.ZeroMemory(pfx);}
    }
    internal static X509Certificate2 CreateCertificate(IPAddress ip,RSA rsa){
        var req=new CertificateRequest("CN="+ip,rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var san=new SubjectAlternativeNameBuilder();san.AddIpAddress(ip);req.CertificateExtensions.Add(san.Build());
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));
        var usages=new OidCollection{new Oid("1.3.6.1.5.5.7.3.1")};req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(usages,true));
        return req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddMinutes(15));
    }
    Task<InlineApprovalPane.Decision> AskInline(string title,string message,CancellationToken caller=default,bool canRemember=false,string? fullText=null,string acceptText="تأیید",string? comparisonMark=null)
    {
        async Task<InlineApprovalPane.Decision> ShowRequest(){
            if(life.IsCancellationRequested||caller.IsCancellationRequested||approval.Pending)return InlineApprovalPane.Denied;
            // New requests appear on this existing window, never as a modal message box.
            if(!layoutOnly&&WindowState==WindowState.Minimized){WindowState=WindowState.Normal;Show();}
            var result=await approval.AskAsync(title,message,life.Token,caller,canRemember,fullText,acceptText,comparisonMark:comparisonMark);
            if(!result.Approved&&status.Text.Length==0)status.Text="درخواست رد شد یا زمان آن به پایان رسید.";
            return result;
        }
        return Dispatcher.CheckAccess()?ShowRequest():Dispatcher.InvokeAsync(ShowRequest).Task.Unwrap();
    }
    void ManageTrustedPhones(){
        if(mode=="remote")remoteTabs.SelectedIndex=2;
        trustedPanel.Visibility=Visibility.Visible;
        void Refresh(){
            trustedPanel.Children.Clear();
            try{
                var phones=TrustedPhones.List();
                if(ReconnectGrant.Load() is {} grant){
                    var revoke=new Button{Content="لغو اعتماد ماندگار "+grant.Device[..16]};
                    revoke.Click+=async(_,_)=>{if((await AskInline("لغو اعتماد ماندگار","اتصال خودکار لغو و نشست بسته شود؟",acceptText:"لغو اعتماد")).Approved){ReconnectGrant.Revoke();await Stop();Refresh();}};
                    trustedPanel.Children.Add(revoke);
                    trustedPanel.Children.Add(new TextBlock{Text="شیوهٔ تأیید همین گوشی: "+(grant.FullDownloadsApproved&&grant.Downloads?"کنترل کامل مرکز دانلود":"هر عملیات در رایانه"),TextWrapping=TextWrapping.Wrap});
                    if(grant.Downloads){
                        bool full=!grant.FullDownloadsApproved;
                        var change=new Button{Content=full?"فعال‌کردن کنترل کامل مرکز دانلود":"بازگشت به تأیید هر عملیات"};
                        change.Click+=async(_,_)=>{
                            string description=full?
                                "فقط برای گوشی شناسه "+grant.Device[..16]+": شروع/توقف/ادامه، دریافت، پخش، تغییر نام، حذف سابقه و انتقال به سطل بازیافت بدون پرسش تکراری رایانه اما با انتخاب صریح گوشی. مجوزهای دیگر تغییر نمی‌کنند و حذف دائمی مجاز نیست. اگر مدیر دانلود بسته باشد، درخواست فهرست همین گوشی می‌تواند فقط مدیر دانلود نصب‌شده را راه‌اندازی کند.":
                                "برای همین گوشی، دوباره هر عملیات مرکز دانلود روی رایانه تأیید خواهد شد.";
                            if(!(await AskInline("تغییر شیوهٔ تأیید",description,acceptText:full?"تأیید کنترل کامل این گوشی":"تأیید حالت جداگانه")).Approved)return;
                            try{
                                if(ReconnectGrant.Load()!=grant){Refresh();return;}
                                var changed=DownloadApprovalPolicy.ChangeMode(grant,full,true,grant.Active());
                                if(changed==null){status.Text="برای فعال‌کردن کنترل کامل، شبکهٔ مورد اعتماد باید در دسترس باشد.";return;}
                                // New generation invalidates the old session and
                                // requires a fresh pinned-device connection.
                                changed.Save();await Stop();
                                if(changed.Active())await Launch(true,true);
                                Refresh();
                            }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.SecurityException){
                                status.Text=FriendlyError(ex);
                            }
                        };
                        trustedPanel.Children.Add(change);
                    }
                }
                    if (ReconnectGrant.Load() is {Clipboard:true} clipboardGrant)
                    {
                        bool full=!clipboardGrant.FullClipboardApproved;
                        var changeClipboard=new Button{Content=full?"فعال‌سازی کنترل مستقیم کلیپ‌بورد":"بازگشت کلیپ‌بورد به تأیید هر درخواست"};
                        trustedPanel.Children.Add(new TextBlock{Text=full?"کلیپ‌بورد: تأیید هر درخواست":"کلیپ‌بورد: کنترل مستقیم همین گوشی",TextWrapping=TextWrapping.Wrap});
                        changeClipboard.Click+=async(_,_)=>{
                            string description=full?"همین گوشی می‌تواند با درخواست دستی متن فعلی رایانه را (تا ۸۱۹۲ نویسه) بخواند یا جایگزین کند، بدون تأیید دوباره. متن ممکن است محرمانه باشد. هیچ خواندن خودکاری فعال نمی‌شود.":"هر درخواست کلیپ‌بورد دوباره به تأیید رایانه نیاز دارد.";
                            if(!(await AskInline("تغییر شیوهٔ تأیید کلیپ‌بورد",description,acceptText:full?"تأیید کنترل مستقیم":"تأیید هر درخواست")).Approved)return;
                            try{
                                if(ReconnectGrant.Load()!=clipboardGrant){Refresh();return;}
                                var changed=ClipboardApprovalPolicy.ChangeMode(clipboardGrant,full,true,clipboardGrant.Active());
                                if(changed==null)return;
                                changed.Save();await Stop();if(changed.Active())await Launch(true,true);Refresh();
                            }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.SecurityException){status.Text=FriendlyError(ex);}
                        };
                        trustedPanel.Children.Add(changeClipboard);
                    }
                    if(ReconnectGrant.Load() is {} fileGrant){
                        bool full=!fileGrant.FullFilesApproved;
                        var changeFiles=new Button{Content=full?"فعال‌سازی انتقال مستقیم فایل‌های پوشه اختصاصی":"لغو انتقال مستقیم فایل"};
                        trustedPanel.Children.Add(new TextBlock{Text="انتقال فایل: "+(full?"خاموش":"پوشه اختصاصی فعال"),TextWrapping=TextWrapping.Wrap});
                        changeFiles.Click+=async(_,_)=>{
                            string scope="فقط همین گوشی؛ دریافت در "+TrustedFileExchange.Inbox+" و ارسال از "+TrustedFileExchange.Outbox+". بدون حذف یا جایگزینی فایل و بدون مسیر دیگر.";
                            if(!(await AskInline("تغییر اجازهٔ انتقال فایل",full?scope:"انتقال مستقیم غیرفعال می‌شود.",acceptText:full?"تأیید انتقال مستقیم":"لغو انتقال مستقیم")).Approved)return;
                            try{
                                if(ReconnectGrant.Load()!=fileGrant){Refresh();return;}
                                var changed=TrustedFileExchange.ChangeMode(fileGrant,full,true,fileGrant.Active());
                                if(changed==null||(full&&!TrustedFileExchange.Prepare())){status.Text="پوشه‌های امن یا شبکه آماده نیستند.";return;}
                                changed.Save();await Stop();if(changed.Active())await Launch(true,true);Refresh();
                            }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.SecurityException){status.Text=FriendlyError(ex);}
                        };
                        trustedPanel.Children.Add(changeFiles);
                    }
                if(phones.Length==0)trustedPanel.Children.Add(new TextBlock{Text="گوشی مورد اعتمادی ثبت نشده است."});
                foreach(var id in phones){
                    var remove=new Button{Content="حذف اعتماد به گوشی  "+id[..16]};
                    remove.Click+=async(_,_)=>{
                        if(!(await AskInline("حذف اعتماد","اعتماد به همین گوشی "+id[..16]+" حذف شود؟",acceptText:"حذف اعتماد")).Approved)return;
                        TrustedPhones.Forget(id);Refresh();
                    };
                    trustedPanel.Children.Add(remove);
                }
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){status.Text="فهرست گوشی‌های مورد اعتماد در دسترس نیست.";}
        }
        Refresh();
    }
    System.Windows.Forms.NotifyIcon? trustedNotice;

    bool NotifyTrusted(string id)
    {
        try{
            trustedNotice??=new System.Windows.Forms.NotifyIcon{
                Icon=System.Drawing.SystemIcons.Information,Text="H Suite • H.Remote",Visible=true
            };
            trustedNotice.ShowBalloonTip(5000,"گوشی مورد اعتماد متصل شد",
                "H.Remote • "+id[..16],System.Windows.Forms.ToolTipIcon.Info);
            status.Text="گوشی مورد اعتماد متصل شد • "+id[..16];
            return true;
        }catch(System.ComponentModel.Win32Exception){
            status.Text="نمایش اعلان ممکن نشد. نشست را دوباره راه‌اندازی کنید.";
            return false;
        }
    }

    async Task<bool> ConfirmNearby(string mark,string? deviceId,CancellationToken disconnected){
        await StopDiscovery();
        return await Dispatcher.InvokeAsync(async ()=>{
            var current=server;
            if(current==null||life.IsCancellationRequested||disconnected.IsCancellationRequested)return false;
            if(deviceId!=null&&TrustedPhones.Contains(deviceId))return NotifyTrusted(deviceId);
            var answer=await AskInline("درخواست اتصال اندروید","نشان اتصال گوشی را با نشان زیر تطبیق دهید."+(deviceId==null?"":"\nشناسه: "+deviceId[..16])+"\nفقط اگر نشان هر سه بخش روی گوشی و رایانه یکسان است، اتصال را تأیید کنید.",disconnected,canRemember:deviceId!=null,acceptText:"تأیید اتصال",comparisonMark:mark);
            if(!answer.Approved||disconnected.IsCancellationRequested||life.IsCancellationRequested||!ReferenceEquals(current,server))return false;
            if(answer.Remember&&deviceId!=null){
                try{TrustedPhones.Remember(deviceId);}
                catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){status.Text="شناسهٔ گوشی ذخیره نشد؛ تأیید این نشست برقرار است.";}
            }
            status.Text="گوشی متصل شد.";return true;
        }).Task.Unwrap();
    }
    async Task<bool> ConfirmNativePair(){
        CancellationToken caller=requestCancellation.Value;
        await StopDiscovery();
        return await Dispatcher.InvokeAsync(async ()=>{
            var current=server;if(current==null||life.IsCancellationRequested||caller.IsCancellationRequested)return false; var answer=await AskInline("درخواست اتصال","به گوشی دارای این کد اجازهٔ اتصال به همین نشست را می‌دهید؟",caller,acceptText:"تأیید اتصال");
            return answer.Approved&&!caller.IsCancellationRequested&&!life.IsCancellationRequested&&ReferenceEquals(current,server);
        }).Task.Unwrap();
    }
    async Task StopDiscovery(){
        var current=Interlocked.Exchange(ref discovery,null);
        if(current!=null)await current.DisposeAsync();
    }
    static string Token()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    async Task Expire(WebApplication app){
        try{await Task.Delay(TimeSpan.FromMinutes(15),life.Token);if(server==app){
            bool resume=reconnectGrant?.Active()==true;await Stop();
            if(resume&&!life.IsCancellationRequested)await Launch(true,true);
        }}
        catch(OperationCanceledException){}catch(Exception e){await Stop();status.Text=FriendlyError(e);}
    }
    async Task Stop(){
        approval.Cancel();
        allowDownloadCenter.IsChecked=false;
        transferGeneration++;SetSharingEditable(true);
        if(mode=="remote"){
            trustedNotice?.Dispose();trustedNotice=null;
            allowRemoteFiles.IsChecked=false;
            allowRemoteClipboard.IsChecked=false;phoneClipboard.IsChecked=false;phoneFiles.IsChecked=false;
            allowPlaylist.IsChecked=false;
            remoteSelected=Array.Empty<string>();
            UpdateRemoteSelection();
        }
        transferBar.IsIndeterminate=false;
        var app=server;server=null;var audio=Interlocked.Exchange(ref sharedPlaylist,Array.Empty<SharedAudio>());var cert=Interlocked.Exchange(ref nativeCertificate,null);
        try{await StopDiscovery();manualDetails.Text="";manualDetails.Visibility=Visibility.Collapsed;qr.Source=null;qr.Visibility=Visibility.Collapsed;status.Text="آمادهٔ شروع دوباره.";url.IsReadOnly=false;start.Content="شروع نشست خصوصی";nativeStart.Content="جفت‌سازی امن اندروید";nativeCode.Text="";nativeCode.Visibility=Visibility.Collapsed;
        if(app!=null){
            using var limit=new CancellationTokenSource(1200);
            try{await app.StopAsync(limit.Token);}catch(OperationCanceledException){}
            await app.DisposeAsync();
        }
        }finally{foreach(var track in audio)track.Dispose();cert?.Dispose();}
    }
    void PublishProgress(int generation,TransferUpdate update){
        if(Dispatcher.HasShutdownStarted||life.IsCancellationRequested)return;
        _=Dispatcher.InvokeAsync(()=>{
            if(generation!=transferGeneration)return;
            transferBar.IsIndeterminate=update.Phase=="waiting";
            transferBar.Value=update.Total>0?Math.Min(100.0,100.0*update.Bytes/update.Total):0;
            string phase=update.Phase switch{"waiting"=>"منتظر تأیید","transfer"=>"در حال انتقال","received"=>"ذخیره شد","sent"=>"ارسال از رایانه تمام شد","partial"=>"ارسال ناقص یا بخشی از فایل","denied"=>"دریافت رد شد",_=>"انتقال ناموفق"};
            transferLabel.Text=(update.Direction=="send"?"ارسال":"دریافت")+" • "+update.Name+"\n"+phase+" • "+update.Bytes.ToString("N0")+" / "+update.Total.ToString("N0")+" بایت";
        });
    }
    Task<string?> ApproveUpload(IncomingFile file){
        CancellationToken caller=requestCancellation.Value;
        return Dispatcher.InvokeAsync(async ()=>{
        var current=server;if(current==null||life.IsCancellationRequested||caller.IsCancellationRequested)return null;
        var prefs=receivePreferences;
        if(!ReceiveFiles.SafeDirectory(prefs.Folder,false)){status.Text="پوشهٔ پیش‌فرض دریافت معتبر نیست؛ تنظیمات را بررسی کنید.";return null;}
        string name=ReceiveFiles.SafeName(file.Name);
        if(prefs.AskName){
            if(!(await AskInline("دریافت فایل","فایل «"+name+"» ("+file.Size.ToString("N0")+" بایت) دریافت شود؟ پس از تأیید، محل ذخیره را انتخاب کنید.",caller,acceptText:"انتخاب محل ذخیره")).Approved||!ReferenceEquals(current,server)||life.IsCancellationRequested||caller.IsCancellationRequested)return null;
            try{Directory.CreateDirectory(prefs.Folder);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){status.Text="پوشهٔ دریافت در دسترس نیست.";return null;}
            if(!ReceiveFiles.SafeDirectory(prefs.Folder,true))return null;
            var dlg=new Microsoft.Win32.SaveFileDialog{FileName=name,Title="ذخیرهٔ فایل دریافتی • "+file.Size.ToString("N0")+" بایت",OverwritePrompt=false,AddExtension=false};
            if(Directory.Exists(prefs.Folder))dlg.InitialDirectory=prefs.Folder;
            else {var parent=Path.GetDirectoryName(prefs.Folder);if(parent!=null&&Directory.Exists(parent))dlg.InitialDirectory=parent;}
            if(dlg.ShowDialog(this)!=true||!ReferenceEquals(current,server)||life.IsCancellationRequested||caller.IsCancellationRequested)return null;
            return ReceiveFiles.SafeTarget(dlg.FileName)?dlg.FileName:null;
        }
        if(!(await AskInline("دریافت فایل","فایل «"+name+"» ("+file.Size.ToString("N0")+" بایت) در پوشهٔ پیش‌فرض ذخیره شود؟",caller,acceptText:"دریافت فایل")).Approved||!ReferenceEquals(current,server)||life.IsCancellationRequested||caller.IsCancellationRequested)return null;
        try{return ReceiveFiles.NextPath(prefs.Folder,name);}catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){status.Text="محل ذخیرهٔ فایل معتبر نیست.";return null;}
    }).Task.Unwrap();}
    Task<string?> Approve(string action,string value){
        CancellationToken caller=requestCancellation.Value;
        return Dispatcher.InvokeAsync(async ()=>{
        var current=server;if(current==null||life.IsCancellationRequested||caller.IsCancellationRequested)return null;
        bool Valid()=>ReferenceEquals(current,server)&&!life.IsCancellationRequested&&!caller.IsCancellationRequested;
        if(action=="file"){
            if(!(await AskInline("دریافت فایل","درخواست دریافت فایل "+value+" بایت؛ محل ذخیره را انتخاب کنید.",caller,acceptText:"انتخاب محل ذخیره")).Approved||!Valid())return null;
            var save=new Microsoft.Win32.SaveFileDialog{FileName="received.bin",Title="ذخیرهٔ فایل دریافتی • "+value+" بایت",OverwritePrompt=true};
            return save.ShowDialog(this)==true&&Valid()&&!File.Exists(save.FileName)?save.FileName:null;
        }
        if(action=="download")
            return (await AskInline("دریافت دانلود کامل","گوشی جفت‌شده می‌خواهد این فایل را دریافت کند:\n"+value,caller,acceptText:"ارسال به گوشی")).Approved&&Valid()?"OK":null;
        if(action.StartsWith("dc_",StringComparison.Ordinal)){
            // Direct approvals are bound to the authenticated download route in Create().
            string? message=action switch{
                "dc_enqueue"=>"این پیوند عمومی به صف دانلود رایانه اضافه و شروع شود؟",
                "dc_pause"=>"توقف موقت دانلود انتخاب‌شده روی رایانه؟",
                "dc_resume"=>"ادامه دانلود انتخاب‌شده روی رایانه؟",
                "dc_remove"=>"فقط این ردیف از فهرست مدیر دانلود حذف شود؟ فایل رایانه باقی می‌ماند.",
                "dc_rename"=>"نام واقعی همین فایل کامل و ردیف سابقه تغییر کند؟ پسوند حفظ می‌شود و فایل دیگری جایگزین نمی‌شود.",
                "dc_delete"=>"این فایل دانلودشده به سطل بازیافت ویندوز منتقل شود؟ سابقهٔ دانلود باقی می‌ماند.",
                "dc_receive"=>"این فایل به گوشی جفت‌شده ارسال شود؟",
                "dc_stream"=>"پخش ویدیو/صوت این فایل در همین نشست گوشی مجاز شود؟",
                _=>null};
            if(message==null)return null;
            return (await AskInline("درخواست مرکز دانلود",message+"\n\n"+value,caller,acceptText:action=="dc_delete"?"انتقال به سطل بازیافت":"تأیید عملیات")).Approved&&Valid()?"OK":null;
        }
        bool directClip=action is ("trusted_clip_read" or "trusted_clip_write");if(directClip)action=action=="trusted_clip_read"?"read":"write";
        if(directClip&&!ClipboardApprovalPolicy.CanSkip(reconnectGrant,reconnectGrant?.Device,reconnectGrant?.Active()==true,allowRemoteClipboard.IsChecked==true,action))return null;
        if(action is not ("read" or "write")||(reconnectGrant!=null&&(!reconnectGrant.Clipboard||!reconnectGrant.Active())))return null;
        bool read=action=="read";
        string text;
        try{text=read?Clipboard.GetText():value;}catch(System.Runtime.InteropServices.ExternalException){status.Text="کلیپ‌بورد در دسترس نیست؛ دوباره تلاش کنید.";return null;}
        if(text.Length>8192)return null;
        string prompt=read?"این متن را به گوشی جفت‌شده ارسال می‌کنید؟":"متن کلیپ‌بورد رایانه جایگزین شود؟";
        if(!directClip){
        var answer=await AskInline("تأیید اشتراک متن",prompt+" ("+text.Length.ToString("N0")+" نویسه)",caller,fullText:text,acceptText:read?"ارسال همین متن":"جایگزینی متن");
        if(!answer.Approved||!Valid()||(reconnectGrant!=null&&(!reconnectGrant.Clipboard||!reconnectGrant.Active())))return null;
        }
        if(!Valid()||(directClip&&!ClipboardApprovalPolicy.CanSkip(reconnectGrant,reconnectGrant?.Device,reconnectGrant?.Active()==true,allowRemoteClipboard.IsChecked==true,action)))return null;
        try{if(!read)Clipboard.SetText(text);}catch(System.Runtime.InteropServices.ExternalException){status.Text="عملیات کلیپ‌بورد انجام نشد.";return null;}
        return read?text:"OK";
    }).Task.Unwrap();}
    internal static WebApplication Create(string mode,string[] files,string key,IPAddress ip,X509Certificate2? cert,Func<string,string,Task<string?>> confirm,Func<string>? snapshot=null,Func<Task<bool>>? confirmPair=null,SharedAudio? audio=null,int port=17484,bool remoteFilesEnabled=false,ManagedDownloadEntry[]? completedDownloads=null,string dropDirection="both",Func<IncomingFile,Task<string?>>? receiveApproval=null,Action<TransferUpdate>? progress=null,Func<string,string?,CancellationToken,Task<bool>>? confirmNearby=null,SharedAudio[]? playlist=null,bool remoteDownloadCenterEnabled=false,Func<DownloadCenterRequest,CancellationToken,Task<DownloadCenterReply?>>? downloadCenterExchange=null,bool remoteClipboardEnabled=false,
        Func<ReconnectGrant?>? reconnect=null,Func<string,Task<bool>>? trustedNotice=null,
        Func<string,string?,CancellationToken,Task<bool>>? enroll=null)
    {
        var builder=WebApplication.CreateSlimBuilder(Array.Empty<string>());
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(o=>{
            o.Limits.MaxConcurrentConnections=12;o.Limits.MaxRequestBodySize=256L*1024*1024;
            if(cert==null)o.Listen(IPAddress.Loopback,port);
            else o.Listen(ip,port,p=>p.UseHttps(cert));
        });
        var app=builder.Build();var session=Token();int paired=0,busy=0;
        var challenges=new ReconnectChallenge();
        string? trustedDevice=null;
        string? stablePin=reconnect!=null&&cert!=null?ReconnectGrant.KeyPin(cert):null;
        bool TrustedValid()=>trustedDevice!=null && reconnect?.Invoke() is {} g && g.Device==trustedDevice && g.Active();
        var page=H.UI.Typography.ApplyWebFont(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"companion.html")));
        app.Use(async(ctx,next)=>{
            var req=ctx.Request;
            if(reconnect!=null&&!ReconnectGrant.LocalPeer(ip,ctx.Connection.RemoteIpAddress)){ctx.Response.StatusCode=403;return;}
            ctx.Response.Headers["Cache-Control"]="no-store";
            ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
            ctx.Response.Headers["Content-Security-Policy"]="default-src 'self'; frame-ancestors 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; font-src 'self' data:; base-uri 'none'";
            ctx.Response.Headers["Referrer-Policy"]="no-referrer";
            if(req.Path!="/" && (req.Headers["Sec-Fetch-Site"]=="cross-site" ||
              (req.Method=="POST" && req.Headers["X-HSuite"]!="1") ||
              (req.Path!="/pair" && req.Path!="/trusted-challenge" && (paired!=1 || req.Cookies["h_"+mode]!=session || (reconnect!=null&&!TrustedValid()))))){
                ctx.Response.StatusCode=403;return;
            }
            var previousCancellation=requestCancellation.Value;requestCancellation.Value=ctx.RequestAborted;try{await next();}finally{requestCancellation.Value=previousCancellation;}
        });
        app.MapGet("/",()=>Results.Content(page,"text/html; charset=utf-8"));
        var tracks=playlist ?? (audio==null ? Array.Empty<SharedAudio>() : new[]{audio});
        bool audioEnabled=mode=="remote"&&tracks.Length>0&&confirmPair!=null;
        bool filesEnabled=mode=="drop" || (mode=="remote"&&confirmPair!=null&&remoteFilesEnabled);
        bool uploadEnabled=filesEnabled&&(mode!="drop"||dropDirection!="send");
        bool selectedEnabled=(mode=="gallery"||filesEnabled)&&(mode!="drop"||dropDirection!="receive");
        void Report(TransferUpdate update){try{progress?.Invoke(update);}catch(InvalidOperationException){}}
        Stream Track(Stream stream,string name)=>progress==null?stream:new ProgressReadStream(stream,name,Report);
        bool clipboardEnabled=mode=="clipboard"||(mode=="remote"&&confirmPair!=null&&cert!=null&&remoteClipboardEnabled);
        bool downloadsEnabled=mode=="remote"&&confirmPair!=null&&completedDownloads!=null;
        var remoteFiles=(mode=="remote"&&filesEnabled)||(mode=="drop"&&selectedEnabled)?RemoteTransfer.Selected(files):Array.Empty<ManagedDownloadEntry>();
        var completed=downloadsEnabled?RemoteTransfer.Snapshot(completedDownloads!):Array.Empty<ManagedDownloadEntry>();
        bool downloadCenterEnabled=mode=="remote"&&cert!=null&&confirmPair!=null&&remoteDownloadCenterEnabled;
        IResult SessionInfo()=>Results.Json(new{mode,names=mode is "remote" or "drop"?remoteFiles.Select(e=>e.Name).ToArray():files.Select(Path.GetFileName).ToArray(),
            statusEnabled=mode=="dashboard"&&snapshot!=null||mode=="remote"&&confirmPair!=null&&cert!=null,audio=audioEnabled,audioName=audioEnabled?tracks[0].Name:null,audioTracks=audioEnabled&&playlist!=null?tracks.Select(t=>t.Name).ToArray():null,filesEnabled,downloadsEnabled,downloadCenterEnabled,clipboardEnabled,uploadEnabled,downloadSelectedEnabled=selectedEnabled,trustedReconnect=TrustedValid()?stablePin:null,phoneDownloads=DownloadApprovalPolicy.Full(reconnect?.Invoke(),trustedDevice,TrustedValid(),downloadCenterEnabled),trustedFiles=TrustedFileExchange.Allowed(reconnect?.Invoke(),trustedDevice,TrustedValid()),clipboardApprovalMode=ClipboardApprovalPolicy.Full(reconnect?.Invoke(),trustedDevice,TrustedValid(),clipboardEnabled)?"trusted-full":"granular",downloadApprovalMode=DownloadApprovalPolicy.Full(reconnect?.Invoke(),trustedDevice,TrustedValid(),downloadCenterEnabled)?"trusted-full":"granular", trustedRemainingMillis=TrustedValid()&&cert!=null?(long)Math.Clamp((cert.NotAfter.ToUniversalTime()-DateTime.UtcNow).TotalMilliseconds,0,900000):0});
        app.MapGet("/session",SessionInfo);
        app.MapGet("/trusted-challenge",IResult ()=>reconnect?.Invoke()?.Active()==true&&challenges.Issue(DateTimeOffset.UtcNow) is {} nonce ? Results.Text(nonce):Results.Unauthorized());
        if(downloadCenterEnabled){
            Task<string?> ConfirmDownload(string action,string value)
            {
                // Middleware has verified the current cookie and local peer.
                // Do not permit stale, revoked or unbound grants to skip a prompt.
                if(Volatile.Read(ref paired)==1&&!requestCancellation.Value.IsCancellationRequested&&
                    DownloadApprovalPolicy.CanSkip(reconnect?.Invoke(),trustedDevice,TrustedValid(),downloadCenterEnabled,action))
                    return Task.FromResult<string?>("OK");
                return confirm(action,value);
            }
            var trustedDownloadService=new TrustedDownloadService();
            async Task<DownloadCenterReply?> ExchangeDownload(DownloadCenterRequest command,CancellationToken ct)
            {
                var exchange=downloadCenterExchange??DownloadCenterPipe.SendAsync;
                var reply=await exchange(command,ct);
                bool Allowed()=>Volatile.Read(ref paired)==1&&!ct.IsCancellationRequested&&
                    DownloadApprovalPolicy.CanStartManager(reconnect?.Invoke(),trustedDevice,TrustedValid(),downloadCenterEnabled,Bus.Enabled);
                if(command.Action=="list"&&downloadCenterExchange==null&&reply is not {Ok:true,Entries:not null}&&Allowed())
                    return await trustedDownloadService.ListAfterStart(Allowed,ct)??reply;
                return reply;
            }
            new DownloadCenterSession(ExchangeDownload,ConfirmDownload,()=>(reconnect==null||TrustedValid())&&(downloadCenterExchange!=null||Bus.Enabled)).Map(app);
        }
        app.MapPost("/pair",async Task<IResult> (HttpContext ctx)=>{
            var headers=ctx.Request.Headers;
            string? mark=null;
            string? deviceId=null;
            bool renewing=headers.ContainsKey("X-HSuite-Trusted");
            if(renewing){
                var nonce=headers["X-HSuite-Trusted"].ToString();
                if(stablePin==null || reconnect?.Invoke() is not {} grant || !grant.Active()
                    || headers.ContainsKey("X-Code") || headers.ContainsKey("X-HSuite-Nearby") || nonce.Length!=48 || !nonce.All(char.IsAsciiHexDigitUpper)
                    || !challenges.Consume(nonce,DateTimeOffset.UtcNow))return Results.Unauthorized();
                deviceId=TrustedPhones.VerifiedId(headers["X-HSuite-Device"].ToString(),headers["X-HSuite-Device-Proof"].ToString(),stablePin,nonce);
                if(deviceId!=grant.Device)return Results.Unauthorized();
            }else if(headers.ContainsKey("X-HSuite-Nearby")){
                var nonce=headers["X-HSuite-Nearby"].ToString();
                if(confirmNearby==null || confirmPair==null || cert==null || headers.ContainsKey("X-Code") ||
                    nonce.Length!=48 || !nonce.All(char.IsAsciiHexDigitUpper))return Results.Unauthorized();
                var pin=cert.GetCertHashString(HashAlgorithmName.SHA256);
                if(headers.ContainsKey("X-HSuite-Device") || headers.ContainsKey("X-HSuite-Device-Proof")){
                    deviceId=TrustedPhones.VerifiedId(headers["X-HSuite-Device"].ToString(),
                        headers["X-HSuite-Device-Proof"].ToString(),pin,nonce);
                    if(deviceId==null)return Results.Unauthorized();
                }
                var hash=SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(pin+nonce));
                mark=Convert.ToHexString(hash.AsSpan(0,6)).Insert(8,"-").Insert(4,"-");
            }else if(reconnect!=null||headers["X-Code"]!=key)return Results.Unauthorized();
            // Reserve the one-shot invitation while the desktop owner compares both screens.
            int prior=renewing?Volatile.Read(ref paired):0;
            if(prior<0||Interlocked.CompareExchange(ref paired,-1,prior)!=prior)return Results.Unauthorized();
            bool accepted=renewing ? trustedNotice!=null&&await trustedNotice(deviceId!) : reconnect!=null ? enroll!=null&&mark!=null&&deviceId!=null&&await enroll(mark,deviceId,ctx.RequestAborted)
                : mark!=null ? await confirmNearby!(mark,deviceId,ctx.RequestAborted) : confirmPair==null || await confirmPair();
            if(!accepted || ctx.RequestAborted.IsCancellationRequested){
                // A declined/aborted invitation is consumed, even on the first attempt.
                // Only an already-enrolled renewal can restore its previous session; its
                // fresh challenge is independently consumed before this reservation.
                if(renewing)Volatile.Write(ref paired,prior);
                return Results.StatusCode(403);
            }
            if(reconnect!=null){trustedDevice=deviceId;if(!TrustedValid()){Volatile.Write(ref paired,0);return Results.Unauthorized();}session=Token();}
            Volatile.Write(ref paired,1);
            ctx.Response.Cookies.Append("h_"+mode,session,new CookieOptions{HttpOnly=true,SameSite=SameSiteMode.Strict,Secure=true,MaxAge=TimeSpan.FromMinutes(15)});
            return SessionInfo();
        });
        if(mode=="gallery"){
            app.MapGet("/file/{id:int}",IResult (int id)=>{
                if(id<0 || id>=files.Length)return Results.NotFound();
                var f=files[id];
                string? type=Path.GetExtension(f).ToLowerInvariant() switch{".png"=>"image/png",".jpg" or ".jpeg"=>"image/jpeg",".webp"=>"image/webp",_=>null};
                return type==null?Results.NotFound():Results.File(f,type);
            });
        }
        if((mode=="remote"&&filesEnabled)||(mode=="drop"&&selectedEnabled))app.MapGet("/file/{id:int}",IResult (int id)=>{
            if(id<0||id>=remoteFiles.Length)return Results.NotFound();
            if(mode=="drop"&&Interlocked.CompareExchange(ref busy,1,0)!=0)return Results.Conflict();
            var stream=RemoteTransfer.Open(remoteFiles[id]);
            if(stream==null){if(mode=="drop")Interlocked.Exchange(ref busy,0);return Results.NotFound();}
            Stream outgoing=mode=="drop"?new ProgressReadStream(stream,remoteFiles[id].Name,update=>{Report(update);if(update.Phase is "sent" or "partial")Interlocked.Exchange(ref busy,0);}):Track(stream,remoteFiles[id].Name);
            return Results.Stream(outgoing,"application/octet-stream",remoteFiles[id].Name,enableRangeProcessing:true);
        });
        if(downloadsEnabled){
            app.MapGet("/downloads",()=>Results.Json(completed.Select((entry,id)=>new{id,name=entry.Name,size=entry.Size,state="completed"}).ToArray()));
            app.MapGet("/download/{id:int}",async Task<IResult>(int id,HttpContext ctx)=>{
                if(id<0||id>=completed.Length)return Results.NotFound();
                if(ctx.Request.Headers.ContainsKey("Range"))return Results.StatusCode(416);
                if(Interlocked.Exchange(ref busy,1)!=0)return Results.Conflict();
                FileStream? stream=null;
                try{
                    var entry=completed[id];
                    stream=RemoteTransfer.Open(entry);
                    if(stream==null)return Results.NotFound();
                    var approval=await confirm("download",entry.Name+" • "+entry.Size+" بایت");
                    if(approval==null||ctx.RequestAborted.IsCancellationRequested)return Results.StatusCode(403);
                    var response=Results.Stream(Track(stream,entry.Name),"application/octet-stream",entry.Name);
                    stream=null; // Results.Stream owns the stream through response completion.
                    return response;
                }finally{stream?.Dispose();Interlocked.Exchange(ref busy,0);}
            });
        }
        if(uploadEnabled)app.MapPost("/upload",async Task<IResult> (HttpContext ctx)=>{
            var n=ctx.Request.ContentLength;
            if(n is null or <=0 or >268435456 || Interlocked.Exchange(ref busy,1)!=0)return Results.BadRequest();
            var supplied=ctx.Request.Headers["X-HSuite-File-Name"];
            var file=new IncomingFile(ReceiveFiles.HeaderName(supplied.Count==1?supplied[0]:null),n.Value);
            long count=0;
            try{
                Report(new("receive",file.Name,0,file.Size,"waiting"));
                var target=receiveApproval==null?await confirm("file",n.ToString()!):await receiveApproval(file);
                if(target==null||ctx.RequestAborted.IsCancellationRequested||!ReceiveFiles.SafeTarget(target)){
                    Report(new("receive",file.Name,0,file.Size,"denied"));return Results.StatusCode(403);
                }
                string tmp=target+"."+Guid.NewGuid().ToString("N")+".part";
                try{
                    await using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
                        Report(new("receive",file.Name,0,file.Size,"transfer"));
                        count=await ReceiveFiles.Copy(ctx.Request.Body,stream,file.Size,bytes=>{count=bytes;Report(new("receive",file.Name,bytes,file.Size,"transfer"));},ctx.RequestAborted);
                    }
                    if(!ReceiveFiles.SafeDirectory(Path.GetDirectoryName(target),true))throw new IOException("Destination changed");
                    File.Move(tmp,target,false);
                    Report(new("receive",Path.GetFileName(target),count,file.Size,"received"));return Results.Ok();
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or OperationCanceledException){
                Report(new("receive",file.Name,count,file.Size,"error"));return Results.BadRequest();
            }finally{Interlocked.Exchange(ref busy,0);}
        });
        if(mode=="remote"&&reconnect!=null&&cert!=null){
            var exchange=new TrustedFileExchange();
            bool Allowed(HttpContext ctx,string cookie)=>!ctx.RequestAborted.IsCancellationRequested&&
                cert.NotAfter.ToUniversalTime()>DateTime.UtcNow&&paired==1&&session==cookie&&
                ctx.Request.Cookies["h_"+mode]==cookie&&
                TrustedFileExchange.Allowed(reconnect.Invoke(),trustedDevice,TrustedValid());
            app.MapGet("/trusted-files",IResult (HttpContext ctx)=>{
                string cookie=session;if(!Allowed(ctx,cookie))return Results.StatusCode(403);
                return Results.Json(exchange.List(()=>Allowed(ctx,cookie)));
            });
            app.MapGet("/trusted-files/{id:int}",IResult (int id,HttpContext ctx)=>{
                string cookie=session;if(!Allowed(ctx,cookie)||ctx.Request.Headers.ContainsKey("Range"))return Results.StatusCode(403);
                if(Interlocked.CompareExchange(ref busy,1,0)!=0)return Results.Conflict();
                var stream=exchange.Open(id,()=>Allowed(ctx,cookie));
                if(stream==null){Interlocked.Exchange(ref busy,0);return Results.NotFound();}
                ctx.Response.OnCompleted(()=>{stream.Dispose();Interlocked.Exchange(ref busy,0);return Task.CompletedTask;});
                ctx.Response.ContentLength=stream.Length;return Results.Stream(stream,"application/octet-stream");
            });
            app.MapPost("/trusted-files/upload",async Task<IResult>(HttpContext ctx)=>{
                string cookie=session;
                if(!Allowed(ctx,cookie))return Results.StatusCode(403);
                long? n=ctx.Request.ContentLength;var supplied=ctx.Request.Headers["X-HSuite-File-Name"];
                if(n is null or <=0 or >268435456||supplied.Count!=1||supplied[0] is not string raw||raw.Length>1800)return Results.BadRequest();
                string name;try{name=Uri.UnescapeDataString(raw);}catch(UriFormatException){return Results.BadRequest();}
                if(!TrustedFileExchange.ValidName(name))return Results.BadRequest();
                if(Interlocked.CompareExchange(ref busy,1,0)!=0)return Results.Conflict();
                try{
                    bool ok=await exchange.Receive(name,n.Value,ctx.Request.Body,()=>Allowed(ctx,cookie),bytes=>Report(new("receive",name,bytes,n.Value,"transfer")),ctx.RequestAborted);
                    Report(new("receive",name,ok?n.Value:0,n.Value,ok?"received":"error"));
                    return ok?Results.Ok():Results.Conflict("File already exists, transfer failed, or permission ended.");
                }finally{Interlocked.Exchange(ref busy,0);}
            });
        }
        if(clipboardEnabled)app.MapPost("/clip/{action}",async Task<IResult> (string action,HttpContext ctx)=>{
            if(action is not ("read" or "write") || ctx.Request.ContentLength is null or <0 or >32768 || Interlocked.Exchange(ref busy,1)!=0)return Results.BadRequest();
            try{
                using var reader=new StreamReader(ctx.Request.Body);
                var value=await reader.ReadToEndAsync(ctx.RequestAborted);
                if(value.Length>8192 || action=="write" && value.Length==0 || action=="read" && value.Length!=0)return Results.BadRequest();
                var response=await confirm(ClipboardApprovalPolicy.CanSkip(reconnect?.Invoke(),trustedDevice,TrustedValid(),clipboardEnabled,action)?"trusted_clip_"+action:action,value);
                return response==null||(reconnect!=null&&!TrustedValid())?Results.StatusCode(403):Results.Text(response);
            }finally{Interlocked.Exchange(ref busy,0);}
        });
        if(mode=="dashboard" && snapshot!=null)app.MapGet("/status",()=>Results.Text(snapshot()));
        if(mode=="remote"&&confirmPair!=null&&cert!=null)app.MapGet("/status",async Task<IResult> (HttpContext ctx)=>{
            string? summary=snapshot!=null?snapshot():await Bus.ReadSummaryAsync(ctx.RequestAborted);
            return summary==null?Results.Conflict():Results.Text(snapshot!=null?summary:Program.PersianSummary(summary));
        });
        if(audioEnabled){
            IResult TrackAudio(int index){
                if(index<0 || index>=tracks.Length)return Results.NotFound();
                var track=tracks[index];
                try{return Results.Stream(track.OpenRange(),track.ContentType,enableRangeProcessing:true);}
                catch(Exception e) when(e is IOException or ObjectDisposedException or UnauthorizedAccessException){return Results.NotFound();}
            }
            app.MapGet("/audio",()=>TrackAudio(0));
            app.MapGet("/audio/{index:int}",(int index)=>TrackAudio(index));
        }
        if(mode=="remote")app.MapPost("/control/{id:int}",async Task<IResult> (int id)=>{
            if(id<1||id>6)return Results.BadRequest();
            return await Bus.Send((ActionCode)id)?Results.Ok():Results.Conflict();
        });
        return app;
    }
}