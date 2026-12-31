using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TrafficWatch.Services;

namespace TrafficWatch.View
{
    internal sealed class TrafficAboutWindow : Window
    {
        internal TrafficAboutWindow(string name,Version? version)
        {
            Title="درباره TrafficWatch";Width=420;Height=275;MinWidth=350;MinHeight=230;ResizeMode=ResizeMode.CanResizeWithGrip;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;FlowDirection=FlowDirection.RightToLeft;FontFamily=new FontFamily("Segoe UI, Tahoma");UseLayoutRounding=true;
            Icon=new BitmapImage(new Uri("pack://application:,,,/TrafficWatch;component/Assets/traffic.ico"));
            H.UI.Glass.Attach(this,TrafficPalette.Dark);
            var panel=new StackPanel();
            var logo=new System.Windows.Shapes.Path{Width=36,Height=36,Stretch=Stretch.Uniform,FlowDirection=FlowDirection.LeftToRight};
            logo.SetResourceReference(System.Windows.Shapes.Path.DataProperty,"TrafficLogoGeometry");logo.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"TrafficAccent");
            var heading=new DockPanel{LastChildFill=true,Margin=new Thickness(0,0,0,9)};DockPanel.SetDock(logo,Dock.Left);heading.Children.Add(logo);
            var text=new TextBlock{Text="پایش مصرف شبکه",FontSize=20,FontWeight=FontWeights.SemiBold,Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center};text.SetResourceReference(TextBlock.ForegroundProperty,"TrafficInk");heading.Children.Add(text);panel.Children.Add(heading);
            TextBlock Line(string value,int size=13){var b=new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,6)};b.SetResourceReference(TextBlock.ForegroundProperty,"TrafficMuted");return b;}
            var info=Line(name+"  •  "+version);info.FlowDirection=FlowDirection.LeftToRight;panel.Children.Add(info);
            panel.Children.Add(Line("ابزار H Suite برای نمایش مصرف و سرعت شبکه. نمودارهای آن فقط وضعیت پایش محلی را نشان می‌دهند."));
            var close=new Button{Content="بستن",HorizontalAlignment=HorizontalAlignment.Left,MinWidth=92,Margin=new Thickness(0,12,0,0),IsCancel=true};close.SetResourceReference(FrameworkElement.StyleProperty,"TrafficButton");close.Click+=(_,_)=>Close();panel.Children.Add(close);
            var card=new Border{Child=panel,Margin=new Thickness(12)};card.SetResourceReference(FrameworkElement.StyleProperty,"TrafficCard");Content=card;
        }
    }
}
