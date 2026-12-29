using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace H.Center;

/// <summary>Explicit, reversible first-run workflow. Neither the firewall nor Android settings are changed.</summary>
internal sealed class ConnectionWizard : Window
{
    readonly string bundle;
    readonly Action<string> openMode;
    readonly TextBlock stepLabel = new(){FontSize=14, Margin=new Thickness(0,0,0,8)};
    readonly TextBlock heading = new(){FontSize=24,FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,0,0,18)};
    readonly StackPanel page = new();
    readonly Button back = new(){MinWidth=95,MinHeight=42,Margin=new Thickness(0,0,8,0)};
    readonly Button next = new(){MinWidth=110,MinHeight=42};
    int step;

    public ConnectionWizard(string bundle,Action<string> openMode)
    {
        this.bundle=bundle;this.openMode=openMode;
        Title="H Suite – راه‌اندازی مرحله‌ای";Width=580;Height=585;MinWidth=420;MinHeight=460;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        CenterChrome.Window(this,"phone");
        var outer=new DockPanel{Margin=new Thickness(24)};
        Content=outer;
        var navigation=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        DockPanel.SetDock(navigation,Dock.Bottom);outer.Children.Add(navigation);
        navigation.Children.Add(back);navigation.Children.Add(next);
        back.Click+=(_,_)=>{if(step>0)step--;Render();};
        next.Click+=(_,_)=>{if(step<2){step++;Render();}else Close();};
        var top=new StackPanel();top.Children.Add(CenterChrome.Heading("phone","H Suite",17));top.Children.Add(stepLabel);top.Children.Add(heading);
        DockPanel.SetDock(top,Dock.Top);outer.Children.Add(top);
        outer.Children.Add(new ScrollViewer{Content=CenterChrome.Card(page),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        Render();
    }

    void Tip(string text)
    {
        page.Children.Add(new TextBlock{Text=text,FontSize=15,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2,7,2,12),FlowDirection=FlowDirection.RightToLeft});
    }
    Button ActionButton(string icon,string caption,Action action)
    {
        var button=new Button{MinHeight=46,Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,5,0,5),HorizontalContentAlignment=HorizontalAlignment.Left};
        IconKit.Decorate(button,icon,caption);
        button.Click+=(_,_)=>{try{action();}catch(Exception e){MessageBox.Show(this,e.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);}};
        page.Children.Add(button);return button;
    }

    static bool HasNpcap()
    {
        // Driver service registration is a presence check, not a packet capture test.
        try
        {
            using var services=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\npcap");
            return services!=null && File.Exists(Path.Combine(Environment.SystemDirectory,"Npcap","wpcap.dll"));
        }catch{return false;}
    }

    internal void VerifyNavigation()
    {
        void Must(bool condition){if(!condition)throw new InvalidOperationException("Wizard navigation contract");}
        Must(step==0 && !back.IsEnabled && stepLabel.Text.EndsWith("۳"));
        next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Must(step==1 && back.IsEnabled && page.Children.OfType<Button>().Any(b=>!b.IsEnabled));
        next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Must(step==2 && page.Children.OfType<Button>().Count()==4);
        back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Must(step==1);
        back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Must(step==0 && !back.IsEnabled);
    }

    void Render()
    {
        page.Children.Clear();
        stepLabel.Text=$"مرحله {step+1} از ۳";
        back.IsEnabled=step>0;back.Content="قبلی";next.Content=step==2?"پایان":"ادامه";
        switch(step)
        {
            case 0:
                heading.Text="بررسی و آماده‌سازی";
                Tip(Environment.Is64BitOperatingSystem?"✓ ویندوز ۶۴ بیتی":"! ویندوز ۶۴ بیتی لازم است.");
                Tip("✓ برنامه‌های ویندوز همراه با Runtime منتشر می‌شوند و نصب جداگانهٔ ‎.NET‎ نیاز نیست.");
                Tip(HasNpcap()?"✓ Npcap شناسایی شد؛ برای TrafficWatch در دسترس است.":"! Npcap شناسایی نشد؛ فقط ضبط بسته‌های TrafficWatch به آن نیاز دارد.");
                ActionButton("downloads","دریافت Npcap از وب‌سایت رسمی",()=>Process.Start(new ProcessStartInfo("https://npcap.com/#download"){UseShellExecute=true}));
                ActionButton("update","بررسی دوباره پیش‌نیازها",Render);
                Tip("نسخهٔ رایگان Npcap به دلیل مجوز توزیع نمی‌شود. پس از نصب رسمی، وضعیت را دوباره بررسی کنید. بدون آن سایر ابزارها قابل استفاده‌اند.");
                break;
            case 1:
                heading.Text="نصب برنامه گوشی";
                var apk=CompanionPackage.VerifiedPath(bundle);
                Tip(apk!=null?"✓ بستهٔ امضاشده در مجموعه وجود دارد؛ صحت SHA-256 آن بررسی شد.":"! در این بیلد بستهٔ تأییدشدهٔ اندروید موجود نیست؛ از APK نامطمئن استفاده نکنید.");
                var export=ActionButton("save","ذخیرهٔ فایل APK در مسیر دلخواه",()=>{
                    var source=CompanionPackage.VerifiedPath(bundle)??throw new InvalidDataException("بسته اندروید تأیید نشد.");
                    var save=new SaveFileDialog{FileName=CompanionPackage.FileName,Filter="Android APK|*.apk",AddExtension=true,OverwritePrompt=true};
                    if(save.ShowDialog(this)!=true)return;
                    if(Path.GetFullPath(save.FileName).Equals(Path.GetFullPath(source),StringComparison.OrdinalIgnoreCase))
                        throw new IOException("مسیر دیگری انتخاب کنید.");
                    File.Copy(source,save.FileName,true);
                    MessageBox.Show(this,"فایل ذخیره شد؛ آن را به گوشی منتقل کنید.",Title,MessageBoxButton.OK,MessageBoxImage.Information);
                });
                export.IsEnabled=apk!=null;
                Tip("گوشی را با USB یا روش دلخواه متصل و APK را منتقل کنید. روی گوشی نصب از همین منبع را در صورت اعتماد خودتان تأیید کنید. ویندوز هیچ تنظیم امنیتی گوشی را تغییر نمی‌دهد.");
                break;
            case 2:
                heading.Text="اتصال امن به گوشی";
                Tip("رایانه و گوشی روی یک شبکهٔ محلی مطمئن باشند. ابزار دلخواه را باز کنید و «جفت‌سازی امن اندروید» را بزنید؛ سپس در برنامهٔ گوشی ورود دستی، QR یا یافتن خودکار را انتخاب کنید.");
                foreach(var option in new[]{("drop","انتقال فایل"),("clipboard","اشتراک متن"),("gallery","نمایش تصاویر"),("remote","کنترل موسیقی و دانلود")})
                {
                    var mode=option.Item1;
                    ActionButton(mode,option.Item2,()=>{openMode(mode);Close();});
                }
                Tip("کد اتصال یک‌بارمصرف است؛ فقط دستگاه خودتان را تأیید کنید. بستن پنجره یا انقضای ۱۵ دقیقه نشست را پایان می‌دهد.");
                break;
        }
    }
}
