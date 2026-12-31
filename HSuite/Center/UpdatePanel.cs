using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
namespace H.Center;

internal static class UpdatePanel
{
    internal static void Attach(Window owner,Panel panel,HttpClient? fixture=null)
    {
        var pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HSuite","check-stable.optin");
        bool testing=fixture!=null || Array.IndexOf(Environment.GetCommandLineArgs(),"--test-center-layout")>=0;
        var status=new TextBlock{FlowDirection=FlowDirection.RightToLeft,Text=$"نسخهٔ فعلی {Updater.Current} · نصب فقط با تأیید شما",Foreground=CenterChrome.Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6)};
        var automatic=new CheckBox{Content="بررسی نسخه هنگام شروع استودیو",IsChecked=!testing && File.Exists(pref),
            Foreground=CenterChrome.Text,Margin=new Thickness(6),MinHeight=32};
        automatic.Click+=(_,_)=>{
            if(testing)return;
            try{
                if(automatic.IsChecked==true){Directory.CreateDirectory(Path.GetDirectoryName(pref)!);File.WriteAllText(pref,"stable");}
                else File.Delete(pref);
            }catch{automatic.IsChecked=File.Exists(pref);status.Text="ذخیرهٔ تنظیمات ممکن نشد.";}
        };
        var notes=new TextBlock{FlowDirection=FlowDirection.RightToLeft,Foreground=CenterChrome.Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6)};
        var scroll=new ScrollViewer{Content=notes,MaxHeight=180,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var meter=new ProgressBar{Minimum=0,Maximum=100,Height=8,FlowDirection=FlowDirection.LeftToRight,Visibility=Visibility.Collapsed};
        Button Action(string text){
            var b=new Button{Content=text,MinHeight=46,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            IconKit.Track(b,"update");return b;
        }
        var check=Action("بررسی به‌روزرسانی مجموعه");
        var install=Action("دریافت و بررسی امضای بسته");
        var cancel=Action("لغو");
        install.Visibility=cancel.Visibility=Visibility.Collapsed;
        foreach(var control in new UIElement[]{automatic,status,scroll,meter,check,install,cancel})panel.Children.Add(control);
        CancellationTokenSource? active=null;
        Release? available=null;
        owner.Closed+=(_,_)=>active?.Cancel();
        cancel.Click+=(_,_)=>active?.Cancel();
        async Task Run(bool download)
        {
            if(active!=null)return;
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(download?20:1));
            active=timeout;
            check.IsEnabled=false;
            install.Visibility=Visibility.Collapsed;
            meter.Visibility=cancel.Visibility=Visibility.Visible;
            meter.Value=0;meter.IsIndeterminate=!download;
            status.Text=download?"در حال دریافت بسته…":"در حال بررسی انتشار پایدار…";
            using var network=fixture==null?Updater.Client():null;
            var client=fixture??network!;
            try{
                if(!download){
                    available=null;notes.Text="";
                    available=await Updater.Check(client,timeout.Token);
                    if(available==null){status.Text=$"برای نسخهٔ فعلی {Updater.Current} انتشار پایدار جدیدتری پیدا نشد.";return;}
                    notes.Text=available.Notes;
                    status.Text=$"نسخهٔ فعلی {Updater.Current} · نسخهٔ جدید {available.Version} · {Math.Max(1,Math.Ceiling(available.Size/1048576d))} مگابایت";
                    if(!Updater.Configured)status.Text+="\nگواهی ناشر در این ساخت تعیین نشده است. نصب غیرفعال است.";
                    else if(!testing)install.Visibility=Visibility.Visible;
                }else if(available!=null && !testing){
                    var progress=new Progress<int>(value=>{
                        if(active!=timeout)return;
                        meter.Value=value;status.Text=value==100?"بررسی امضا و نسخه…":$"دریافت بسته · {value}%";
                    });
                    var started=await Updater.Install(client,available,progress,()=>MessageBox.Show(owner,
                        $"نسخهٔ {available.Version} تأیید شد. کارتان را ذخیره کنید و دانلودها را متوقف کنید. استودیو بسته می‌شود و نصب‌کننده برای خروج عادی برنامه‌های باز اجازه می‌گیرد. ادامه می‌دهید؟",
                        "نصب به‌روزرسانی مجموعه",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes,timeout.Token);
                    if(!started)status.Text="نصب لغو شد؛ هیچ تغییری اعمال نشد. برای تلاش دوباره نسخه را بررسی کنید.";
                }
            }catch(OperationCanceledException){status.Text="عملیات لغو شد یا زمان انتظار پایان یافت. دوباره بررسی کنید.";}
            catch(UpdateUnavailableException ex){status.Text=ex.Message;}
            catch(HttpRequestException){status.Text="دریافت انتشار پایدار ممکن نشد. اتصال و دسترسی به گیت‌هاب را بررسی و دوباره تلاش کنید.";}
            catch{status.Text="اعتبار انتشار، امضای ناشر یا فایل نصب تأیید نشد. نصب انجام نشد. دوباره بررسی کنید.";}
            finally{active=null;check.IsEnabled=true;meter.Visibility=cancel.Visibility=Visibility.Collapsed;}
        }
        check.Click+=async(_,_)=>await Run(false);
        install.Click+=async(_,_)=>await Run(true);
        if(automatic.IsChecked==true){
            bool checkedOnce=false;
            owner.Loaded+=async(_,_)=>{
                if(checkedOnce || automatic.IsChecked!=true)return;
                checkedOnce=true;
                await Run(false);
            };
        }
    }
}
