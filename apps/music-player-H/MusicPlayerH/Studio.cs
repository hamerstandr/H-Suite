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
    readonly List<Slider> bandControls = new();
    public Studio(MainViewModel vm)
    {
        model=vm;
        Title="استودیوی صدا";
        Width=520; Height=420; MinWidth=390; MinHeight=330; ResizeMode=ResizeMode.CanResizeWithGrip; FlowDirection=model.UiFlowDirection; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        FontFamily=new FontFamily("Segoe UI, Tahoma"); UseLayoutRounding=true; SnapsToDevicePixels=true;
        TaskbarItemInfo=new System.Windows.Shell.TaskbarItemInfo{Description=Title};
        H.UI.Glass.Attach(this,PlayerPalette.Dark);
        var panel=new StackPanel{Margin=new Thickness(16)};
        panel.SetResourceReference(TextBlock.ForegroundProperty, "UiText");
        Content=new ScrollViewer{Content=new Border{Child=panel,Background=(Brush)FindResource("UiPanel"),CornerRadius=new CornerRadius(14),Margin=new Thickness(8)}, VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var heading = new DockPanel { LastChildFill=true, Margin=new Thickness(0,0,0,8) };
        var icon = new System.Windows.Shapes.Path { Data=Geometry.Parse("M4 2 H7 V22 H4 Z M10 2 H13 V22 H10 Z M16 2 H19 V22 H16 Z M2 7 H9 V11 H2 Z M8 14 H15 V18 H8 Z M14 4 H21 V8 H14 Z"), Stretch=Stretch.Uniform, Width=30, Height=30, Margin=new Thickness(0,0,10,0), FlowDirection=FlowDirection.LeftToRight };
        icon.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"UiAccent");
        DockPanel.SetDock(icon,Dock.Left); heading.Children.Add(icon);
        heading.Children.Add(new TextBlock{Text=Title,FontSize=21,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
        panel.Children.Add(heading);
        void Label(string s)=>panel.Children.Add(new TextBlock{Text=s,Margin=new Thickness(0,12,0,10),FontSize=16,TextWrapping=TextWrapping.Wrap});
        Label("تنظیم فرکانس‌های صدا (±۱۲ دسی‌بل)");
        var bands=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center,FlowDirection=FlowDirection.LeftToRight};
        panel.Children.Add(bands);
        string[] names={"60","170","310","600","1k","3k","6k","12k","14k","16k"};
        for(uint i=0;i<10;i++){
            uint band=i;
            var col=new StackPanel{Width=46};
            var slider=new Slider{Orientation=Orientation.Vertical,Minimum=-12,Maximum=12,Height=118,Width=34,Value=model.EqualizerBands[band],Style=null,VerticalAlignment=VerticalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(slider,names[i]+" Hz");
            slider.ValueChanged+=(_,_)=>{model.EqualizerBands[band]=(float)slider.Value;model.ApplyEqualizer();}; bandControls.Add(slider);
            col.Children.Add(slider);
            col.Children.Add(new TextBlock{Text=names[i],HorizontalAlignment=HorizontalAlignment.Center});
            bands.Children.Add(col);
        }
        Label("برای پخش فهرست روی گوشی، در استودیو «کنترل و اشتراک رسانه» را باز کنید.");
        var reset = new Button { Content="بازنشانی اکولایزر", Margin=new Thickness(0,8,0,8), Style=(Style)Application.Current.FindResource("ModernButton") };
        reset.Click+=(_,_)=>{foreach(var control in bandControls)control.Value=0;};
        panel.Children.Add(reset);
        var import = new Button { Content="افزودن فایل به پخش‌کننده", Command=model.AddFilesCommand, Margin=new Thickness(0,0,0,8), Style=(Style)Application.Current.FindResource("ModernButton") };
        panel.Children.Add(import);
    }
}
