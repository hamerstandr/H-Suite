using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace H.Center;
public static class Program
{
    static readonly string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,".."));
    internal static string ActionLabel(H.Core.ActionCode code)=>code.ToString() switch{
        "Toggle"=>"پخش / مکث","Next"=>"آهنگ بعدی","Previous"=>"آهنگ قبلی","Stop"=>"توقف پخش",
        "PauseQueue"=>"توقف موقت دانلودها","ResumeQueue"=>"ادامهٔ دانلودها",_=>"فرمان"
    };
    internal static string PersianSummary(string value){
        return string.Join(Environment.NewLine,value.Split(new[]{"\r\n","\n"},StringSplitOptions.RemoveEmptyEntries).Select(line=>{
            var parts=line.Split('·',2,StringSplitOptions.TrimEntries);if(parts.Length!=2)return line;
            var app=parts[0] switch{
                "center"=>"مرکز برنامه‌ها","music-player"=>"پخش موسیقی","download-manager"=>"مدیر دانلود","traffic"=>"شبکه و کنترل","todo"=>"مدیریت کارها","calendar"=>"تقویم",
                "drop"=>"تبادل فایل","remote"=>"کنترل از راه دور","gallery"=>"گالری تصاویر","clipboard"=>"اشتراک متن","focus"=>"تمرکز","notes"=>"یادداشت","storage"=>"فضای دیسک",_=>parts[0]
            };
            var status=parts[1].Replace("online","آنلاین").Replace("downloads","دانلود").Replace("notebooks","یادداشت");
            return app+" • "+status;
        }));
    }
    [STAThread] public static void Main(string[] args)
    {
        if(args.Length==1 && args[0]=="--test-suite"){Smoke.Run().GetAwaiter().GetResult();return;}
        if(args.Length==2 && args[0]=="--open-media"){
            var player=Path.Combine(root,"Player","MusicPlayerH.exe");
            try{
                var request=new ProcessStartInfo(player){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(player)!};
                request.ArgumentList.Add("--open-media");
                request.ArgumentList.Add(args[1]);
                Process.Start(request);
            }catch(Exception ex){MessageBox.Show(ex.Message);}
            return;
        }
        var app=new Application();
        if(args.Length==1 && args[0]=="--test-wizard"){WizardSmoke.Run();return;}
        H.UI.Glass.Install(true);
        CenterChrome.Install(app);
        if(args.Length==2 && args[0]=="--test-center-layout") { app.ShutdownMode=ShutdownMode.OnExplicitShutdown; VisualSmoke.Run(BuildWindow(app,"home",false), args[1]); return; }
        var firstRun=args.Length==1 && args[0]=="wizard";
        bool background=args.Length==1 && args[0]=="--background";
        var mode=args.Length==0||firstRun||background?"home":args[0];
        using var presence=new CompanionStatus.Publisher(mode=="home"?"center":mode,()=>1);
        using var wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
            mode=="home"?@"Local\HSuite.Studio."+System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value:null,out bool first);
        if(mode=="home" && !first){if(!background)wake.Set();return;}
        var main=BuildWindow(app,mode,firstRun);
        if(mode!="home"){app.Run(main);return;}
        using var tray=StudioTray.Attach(main);
        app.MainWindow=main;
        var listener=System.Threading.ThreadPool.RegisterWaitForSingleObject(wake,(_,_)=>main.Dispatcher.InvokeAsync(()=>{
            main.Show();main.WindowState=WindowState.Normal;main.Activate();

        }),null,-1,false);
        main.Closed+=(_,_)=>listener.Unregister(null);
        if(!background)main.Show();
        main.Dispatcher.BeginInvoke(new Action(()=>LinkWindow.StartRemembered(main)));
        app.Run();
    }
    internal static Window BuildWindow(Application app,string mode,bool firstRun)
    {
        H.Core.SuiteServer? hub=null;
        if(mode=="storage")return new Storage();
        if(mode is "drop" or "clipboard" or "gallery" or "remote")return new LinkWindow(mode);
        var panel=new StackPanel{Margin=new Thickness(18)};
        Panel section=panel;
        var scroll=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var win=new Window{Title="H Suite",Content=scroll,Width=mode=="home"?760:535,Height=730,MinWidth=405,MinHeight=450,FlowDirection=FlowDirection.RightToLeft,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        CenterChrome.Window(win,mode=="home"?"center":mode);
        void Group(string title,string icon,bool tiles=false)
        {
            var body=new StackPanel();
            body.Children.Add(CenterChrome.Heading(icon,title,17));
            var card=CenterChrome.Card(body);
            if(tiles && icon=="center")panel.Children.Insert(1,card);
            else if(tiles && icon=="phone")panel.Children.Insert(2,card);
            else panel.Children.Add(card);
            if(tiles){
                var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=1};
                grid.SizeChanged+=(_,_)=>grid.Columns=grid.ActualWidth>=570?2:1;
                body.Children.Add(grid);section=grid;
            }else section=body;
        }
        TextBlock Text(string text,int size=16)
        {
            var t=new TextBlock{Text=text,FontSize=size,FontWeight=size>=20?FontWeights.SemiBold:FontWeights.Normal,
                Foreground=size<=13?CenterChrome.Muted:CenterChrome.Text,Margin=new Thickness(4,5,4,8),TextWrapping=TextWrapping.Wrap};
            section.Children.Add(t);return t;
        }
        Button Add(string name, Action action, string key="help")
        {
            var button=new Button{Content=name,FontSize=14,MinHeight=46,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            IconKit.Track(button,key);
            button.Click+=(_,_)=>{try{action();}catch(Exception e){MessageBox.Show(win,e.Message,win.Title);}};
            section.Children.Add(button);return button;
        }
        void Launch(string relative,string args="")
        {
            var path=Path.Combine(root,relative);
            Process.Start(new ProcessStartInfo(path,args){WorkingDirectory=Path.GetDirectoryName(path)!,UseShellExecute=true});
        }
        if(mode=="focus"){
            win.Title="H.Focus";
            Text("H.Focus   /   تمرکز",24);
            Group("\u0632\u0645\u0627\u0646\u200c\u0633\u0646\u062c","focus");
            var clock=Text("25:00",64);
            var remaining=TimeSpan.FromMinutes(25);
            var watch=new Stopwatch();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
            timer.Tick+=(_,_)=>{
                var left=remaining-watch.Elapsed;
                if(left<=TimeSpan.Zero){
                    if(watch.IsRunning) System.Media.SystemSounds.Asterisk.Play();
                    watch.Reset();remaining=left=TimeSpan.Zero;
                }
                clock.Text=left.ToString(@"mm\:ss");
            };
            timer.Start();
            Add("شروع یا مکث",()=>{if(watch.IsRunning)watch.Stop();else watch.Start();},"play");
            Add("۲۵ دقیقه تمرکز",()=>{watch.Reset();remaining=TimeSpan.FromMinutes(25);},"focus");
            Add("۵ دقیقه استراحت",()=>{watch.Reset();remaining=TimeSpan.FromMinutes(5);},"focus");
        } else if(mode=="notes"){
            win.Title="H.Notes";
            Text("H.Notes   /   یادداشت محلی",22);
            Group("\u06cc\u0627\u062f\u062f\u0627\u0634\u062a\u200c\u0645\u0646","notes");
            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite");
            Directory.CreateDirectory(folder);
            var path=Path.Combine(folder,"notes.txt");
            var editor=new TextBox{Height=320,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                FlowDirection=FlowDirection.RightToLeft,Padding=new Thickness(10),FontSize=16};
            section.Children.Add(editor);
            string original=File.Exists(path)?File.ReadAllText(path):"";
            editor.Text=original;
            var state=Text("فقط روی این رایانه");
            void Save(){
                if(original==editor.Text)return;
                if((File.Exists(path)?File.ReadAllText(path):"")!=original)throw new IOException("فایل در جای دیگری تغییر کرده است. پیش از بارگذاری دوباره، متن ویرایش‌شده را کپی کنید.");
                var tmp=path+Guid.NewGuid().ToString("N");
                File.WriteAllText(tmp,editor.Text);
                File.Move(tmp,path,true);
                original=editor.Text;state.Text="ذخیره شد";
            }
            editor.TextChanged+=(_,_)=>state.Text="ویرایش شده";
            Add("ذخیره",Save,"save");
            win.Closing+=(_,e)=>{try{Save();}catch(Exception x){e.Cancel=true;MessageBox.Show(x.Message);}};
        } else {
            panel.Children.Add(CenterChrome.Heading("center","استودیو • H Suite",24));
            Group("\u0631\u0627\u0647\u200c\u0627\u0646\u062f\u0627\u0632\u06cc","phone");
            void ShowWizard()=>new ConnectionWizard(root,chosen=>Launch(@"Center\H.Center.exe",chosen)){Owner=win}.ShowDialog();
            Add("راه‌اندازی و اتصال گوشی",ShowWizard,"phone");
            if(firstRun)win.Loaded+=(_,_)=>win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(ShowWizard));
            Text("مرکز اتصال و شبکه",13);
            Group("\u0648\u0636\u0639\u06cc\u062a \u0627\u062a\u0635\u0627\u0644","server");
            LinkWindow? dashboard=null;
            var connection=Text("سرور محلی • خاموش",15);
            var toggle=Add("راه‌اندازی سرور H Suite",()=>{},"server");
            var online=Text("",14);online.Visibility=Visibility.Collapsed;
            async System.Threading.Tasks.Task Disconnect()
            {
                if(hub==null)return;
                var old=hub;hub=null;
                dashboard?.Close();
                H.Core.Bus.SetEnabled(false);
                await old.DisposeAsync();
                connection.Text="سرور خاموش است";
                toggle.Content="راه‌اندازی سرور H Suite";
                online.Text="";online.Visibility=Visibility.Collapsed;
            }
            void Connect()
            {
                var next=new H.Core.SuiteServer();
                next.Start();
                hub=next;
                H.Core.Bus.SetEnabled(true);
                connection.Text="سرور فعال است • همین حساب ویندوز";
                toggle.Content="توقف سرور و ارتباط برنامه‌ها";
            }
            toggle.Click+=async(_,_)=>{
                toggle.IsEnabled=false;
                try{if(hub==null)Connect();else await Disconnect();}
                catch(Exception ex){connection.Text=ex.Message;}
                finally{toggle.IsEnabled=true;}
            };
            if(mode=="home")StudioTray.Settings(section);
            if(mode=="home" && !Environment.GetCommandLineArgs().Contains("--test-center-layout")){
                try{Connect();}catch(Exception){connection.Text="ارتباط محلی در دسترس نیست یا استودیو قبلاً فعال است";}
            }
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            timer.Tick+=(_,_)=>{if(hub!=null){online.Text=PersianSummary(hub.Summary());online.Visibility=string.IsNullOrWhiteSpace(online.Text)?Visibility.Collapsed:Visibility.Visible;}};
            timer.Start();
            win.Closed+=(_,_)=>{
                timer.Stop();
                if(hub!=null){
                    H.Core.Bus.SetEnabled(false);
                    var old=hub;hub=null;
                    System.Threading.Tasks.Task.Run(async()=>await old.DisposeAsync()).GetAwaiter().GetResult();
                }
            };
            Add("ساخت داشبورد HTTPS برای گوشی",()=>{
                if(hub==null || !hub.Running){connection.Text="ابتدا سرور H Suite را روشن کنید";return;}
                if(dashboard!=null){dashboard.Activate();return;}
                var current=hub;
                dashboard=new LinkWindow("dashboard",()=>PersianSummary(current.Summary())){Owner=win};
                dashboard.Closed+=(_,_)=>dashboard=null;
                dashboard.Show();
            },"link");
            Text("با روشن کردن سرور، برنامه‌های همین حساب ویندوز می‌توانند وضعیت بفرستند و پخش یا صف دانلود را کنترل کنند.",13);
            Group("\u06a9\u0646\u062a\u0631\u0644 \u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0647\u0627","remote");
            var controls=new WrapPanel();
            section.Children.Add(controls);
            foreach(var code in Enum.GetValues<H.Core.ActionCode>()){
                var label=ActionLabel(code);var action=new Button{Content=label,Padding=new Thickness(12,9,12,9),Margin=new Thickness(3),MinHeight=42};
                action.Click+=async(_,_)=>{
                    action.IsEnabled=false;
                    try{connection.Text=await H.Core.Bus.Send(code)?"فرمان پذیرفته شد":"سرور یا برنامهٔ مقصد آماده نیست";}
                    catch(Exception ex){connection.Text=ex.Message;}
                    finally{action.IsEnabled=true;}
                };
                IconKit.Decorate(action,code switch { H.Core.ActionCode.PauseQueue=>"pause",H.Core.ActionCode.ResumeQueue=>"play",H.Core.ActionCode.Toggle=>"play",H.Core.ActionCode.Stop=>"stop",_=>"remote" },label,20);
                controls.Children.Add(action);
            }
            Group("\u0628\u0631\u0646\u0627\u0645\u0647\u200c\u0647\u0627\u06cc \u0631\u0627\u06cc\u0627\u0646\u0647","center",true);
            Add("شبکه و کنترل • TrafficWatch",()=>Launch(@"Traffic\TrafficWatch.exe"),"traffic");
            Add("پخش موسیقی • Music Player H",()=>Launch(@"Player\MusicPlayerH.exe"),"player");
            Add("مدیر دانلود • DownloadManagerH",()=>Launch(@"Downloads\DownloadManagerH.exe"),"downloads");
            Add("مدیریت کارها • ToDoHWork2",()=>Launch(@"Tasks\ToDoHWork2.exe"),"tasks");
            Add("تقویم شمسی • H.Calendar",()=>Launch(@"Calendar\H.Calendar.exe"),"calendar");
            Add("تمرکز • H.Focus",()=>Launch(@"Center\H.Center.exe","focus"),"focus");
            Add("یادداشت • H.Notes",()=>Launch(@"Center\H.Center.exe","notes"),"notes");
            Add("تحلیل فضای دیسک • H.Storage",()=>Launch(@"Center\H.Center.exe","storage"),"storage");
            Group("\u0627\u0628\u0632\u0627\u0631\u0647\u0627\u06cc \u0647\u0645\u0631\u0627\u0647","phone",true);
            Add("تبادل فایل • H.Drop",()=>Launch(@"Center\H.Center.exe","drop"),"drop");
            Add("اشتراک متن • H.Clipboard",()=>Launch(@"Center\H.Center.exe","clipboard"),"clipboard");
            Add("گالری تصاویر • H.Gallery",()=>Launch(@"Center\H.Center.exe","gallery"),"gallery");
            Add("کنترل موسیقی، دانلود و فایل • H.Remote",()=>Launch(@"Center\H.Center.exe","remote"),"remote");
            Group("\u0634\u062e\u0635\u06cc\u200c\u0633\u0627\u0632\u06cc \u0648 \u0628\u0647\u200c\u0631\u0648\u0632\u0631\u0633\u0627\u0646\u06cc","theme");
            Add("تغییر رنگ منو",()=>H.Core.Bus.SetViolet(!H.Core.Bus.Violet),"theme");
            var status=Text("به‌روزرسانی با تأیید شما",13);
            async void Update(){
                try{
                    using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(15)};
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("HSuite/1.0");
                    using var response=JsonDocument.Parse(await client.GetStringAsync("https://api.github.com/repos/hamerstandr/H-Suite/actions/workflows/h-suite.yml/runs?branch=main&event=push&status=success&per_page=1"));
                    long run=response.RootElement.GetProperty("workflow_runs")[0].GetProperty("id").GetInt64();
                    if(run<=long.Parse(File.ReadAllText(Path.Combine(root,"build.txt")))){status.Text="نسخه به‌روز است";return;}
                    if(MessageBox.Show("دریافت بسته از گیت‌هاب و نصب خودکار پس از بررسی امضا؟ ابتدا برنامه‌های مجموعه را ببندید.","H Suite",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
                        status.Text="در انتظار دریافت بسته در مرورگر…";
                        await Updater.Apply(client,run);
                        app.Shutdown();
                    }
                }catch(Exception e){status.Text=e.Message;}
            }
            Add("بررسی به‌روزرسانی مجموعه",Update,"update");
        }
        return win;
    }
}
