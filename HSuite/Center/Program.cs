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
                "center"=>"مرکز برنامه‌ها","music-player"=>"پخش موسیقی","download-manager"=>"مدیر دانلود","traffic"=>"شبکه و کنترل","todo"=>"مدیریت کارها",
                "drop"=>"تبادل فایل","remote"=>"کنترل از راه دور","gallery"=>"گالری تصاویر","clipboard"=>"اشتراک متن","focus"=>"تمرکز","notes"=>"یادداشت","storage"=>"فضای دیسک",_=>parts[0]
            };
            var status=parts[1].Replace("online","آنلاین").Replace("downloads","دانلود").Replace("notebooks","یادداشت");
            return app+" • "+status;
        }));
    }
    static Brush GlassButtonBrush(bool hover){
        if(SystemParameters.HighContrast)return SystemColors.ControlBrush;
        var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
        b.GradientStops.Add(new GradientStop(hover?Color.FromArgb(220,49,111,125):Color.FromArgb(190,31,76,92),0));
        b.GradientStops.Add(new GradientStop(hover?Color.FromArgb(220,36,72,100):Color.FromArgb(175,24,51,75),1));
        b.Freeze(); return b;
    }
    [STAThread] public static void Main(string[] args)
    {
        if(args.Length==1 && args[0]=="--test-suite"){Smoke.Run().GetAwaiter().GetResult();return;}
        var app=new Application();
        if(args.Length==1 && args[0]=="--test-wizard"){WizardSmoke.Run();return;}
        H.UI.Glass.Install(true);
        var firstRun=args.Length==1 && args[0]=="wizard";
        var mode=args.Length==0||firstRun?"home":args[0];
        using var presence=new CompanionStatus.Publisher(mode=="home"?"center":mode,()=>1);
        H.Core.SuiteServer? hub=null;
        if(mode=="storage"){app.Run(new Storage());return;}
        if(mode is "drop" or "clipboard" or "gallery" or "remote"){app.Run(new LinkWindow(mode));return;}
        var panel=new StackPanel{Margin=new Thickness(25)};
        var win=new Window{Title="H Suite",Content=new ScrollViewer{Content=panel},Width=510,Height=705,MinWidth=360,MinHeight=420,FlowDirection=FlowDirection.RightToLeft,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        H.UI.Glass.Attach(win,true);
        IconKit.WindowIcon(win,mode=="home"?"center":mode);
        TextBlock Text(string text,int size=16)
        {
            var t=new TextBlock{Text=text,FontSize=size,Foreground=SystemParameters.HighContrast?SystemColors.ControlTextBrush:Brushes.White,Margin=new Thickness(4,8,4,10),TextWrapping=TextWrapping.Wrap};
            panel.Children.Add(t);return t;
        }
        Button Add(string name, Action action, string key="help")
        {
            var button=new Button{Content=name,Padding=new Thickness(14,9,14,9),Margin=new Thickness(2,4,2,4),
                Background=GlassButtonBrush(false),Foreground=SystemParameters.HighContrast?SystemColors.ControlTextBrush:Brushes.White,FontSize=15,MinHeight=46,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            var rim=new FrameworkElementFactory(typeof(Border));
            rim.SetValue(Border.CornerRadiusProperty,new CornerRadius(14));
            rim.SetValue(Border.PaddingProperty,new Thickness(14,10,14,10));
            rim.SetValue(Border.BorderBrushProperty,new SolidColorBrush(Color.FromArgb(86,167,235,239)));
            rim.SetValue(Border.BorderThicknessProperty,new Thickness(0.7));
            rim.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
            rim.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            button.Template=new ControlTemplate(typeof(Button)){VisualTree=rim};
            IconKit.Track(button,key);
            button.MouseEnter+=(_,_)=>button.Background=GlassButtonBrush(true);
            button.MouseLeave+=(_,_)=>button.Background=GlassButtonBrush(false);
            button.Click+=(_,_)=>{try{action();}catch(Exception e){MessageBox.Show(e.Message);}};
            panel.Children.Add(button);return button;
        }
        void Launch(string relative,string args="")
        {
            var path=Path.Combine(root,relative);
            Process.Start(new ProcessStartInfo(path,args){WorkingDirectory=Path.GetDirectoryName(path)!,UseShellExecute=true});
        }
        if(mode=="focus"){
            win.Title="H.Focus";
            Text("H.Focus   /   تمرکز",24);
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
            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite");
            Directory.CreateDirectory(folder);
            var path=Path.Combine(folder,"notes.txt");
            var editor=new TextBox{Height=320,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                FlowDirection=FlowDirection.RightToLeft,Padding=new Thickness(10),FontSize=16};
            panel.Children.Add(editor);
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
            Text("H Suite   /   مرکز برنامه‌ها",24);
            void ShowWizard()=>new ConnectionWizard(root,chosen=>Launch(@"Center\H.Center.exe",chosen)){Owner=win}.ShowDialog();
            Add("راه‌اندازی و اتصال گوشی",ShowWizard,"phone");
            if(firstRun)win.Loaded+=(_,_)=>win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(ShowWizard));
            Text("مرکز اتصال و شبکه",13);
            LinkWindow? dashboard=null;
            var connection=Text("سرور محلی • خاموش",15);
            var toggle=Add("راه‌اندازی سرور H Suite",()=>{},"server");
            var online=Text("",14);
            async System.Threading.Tasks.Task Disconnect()
            {
                if(hub==null)return;
                var old=hub;hub=null;
                dashboard?.Close();
                H.Core.Bus.SetEnabled(false);
                await old.DisposeAsync();
                connection.Text="سرور خاموش است";
                toggle.Content="راه‌اندازی سرور H Suite";
                online.Text="";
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
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            timer.Tick+=(_,_)=>{if(hub!=null)online.Text=PersianSummary(hub.Summary());};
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
            var controls=new WrapPanel();
            panel.Children.Add(controls);
            foreach(var code in Enum.GetValues<H.Core.ActionCode>()){
                var label=ActionLabel(code);var action=new Button{Content=label,Padding=new Thickness(12,9,12,9),Margin=new Thickness(3),MinHeight=42,Foreground=SystemParameters.HighContrast?SystemColors.ControlTextBrush:Brushes.White,Background=GlassButtonBrush(false)};
                action.Click+=async(_,_)=>{
                    action.IsEnabled=false;
                    try{connection.Text=await H.Core.Bus.Send(code)?"فرمان پذیرفته شد":"سرور یا برنامهٔ مقصد آماده نیست";}
                    catch(Exception ex){connection.Text=ex.Message;}
                    finally{action.IsEnabled=true;}
                };
                IconKit.Decorate(action,code.ToString().Contains("Pause")?"pause":code.ToString().Contains("Resume")||code.ToString().Contains("Play")?"play":"remote",label,20);
                controls.Children.Add(action);
            }
            Add("شبکه و کنترل • TrafficWatch",()=>Launch(@"Traffic\TrafficWatch.exe"),"traffic");
            Add("پخش موسیقی • Music Player H",()=>Launch(@"Player\MusicPlayerH.exe"),"player");
            Add("مدیر دانلود • DownloadManagerH",()=>Launch(@"Downloads\DownloadManagerH.exe"),"downloads");
            Add("مدیریت کارها • ToDoHWork2",()=>Launch(@"Tasks\ToDoHWork2.exe"),"tasks");
            Add("تمرکز • H.Focus",()=>Launch(@"Center\H.Center.exe","focus"),"focus");
            Add("یادداشت • H.Notes",()=>Launch(@"Center\H.Center.exe","notes"),"notes");
            Add("تحلیل فضای دیسک • H.Storage",()=>Launch(@"Center\H.Center.exe","storage"),"storage");
            Text("اتصال گوشی • جفت‌سازی خصوصی",13);
            Add("تبادل فایل • H.Drop",()=>Launch(@"Center\H.Center.exe","drop"),"drop");
            Add("اشتراک متن • H.Clipboard",()=>Launch(@"Center\H.Center.exe","clipboard"),"clipboard");
            Add("گالری تصاویر • H.Gallery",()=>Launch(@"Center\H.Center.exe","gallery"),"gallery");
            Add("کنترل موسیقی، دانلود و فایل • H.Remote",()=>Launch(@"Center\H.Center.exe","remote"),"remote");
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
        app.Run(win);
    }
}