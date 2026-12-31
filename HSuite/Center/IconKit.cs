using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace H.Center;

/// <summary>Original, bundled H Suite artwork; no remote font or icon dependency.</summary>
internal static class IconKit
{
    internal static BitmapImage Load(string key)
    {
        if (key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || key.Contains("..") || key.Contains('/') || key.Contains('\\'))
            throw new ArgumentException("Invalid icon key", nameof(key));
        var icon = new BitmapImage();
        icon.BeginInit();
        icon.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "icons", key + ".png"));
        icon.CacheOption = BitmapCacheOption.OnLoad;
        icon.EndInit();
        icon.Freeze();
        return icon;
    }

    internal static FrameworkElement Content(string key, string caption, int size = 27)
    {
        var row=new Grid { VerticalAlignment=VerticalAlignment.Center };
        row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "icons", key + ".png")))
            row.Children.Add(new Image { SnapsToDevicePixels=true, UseLayoutRounding=true, FlowDirection=FlowDirection.LeftToRight, Source = Load(key), Width = size, Height = size, Margin = new Thickness(0, 0, 9, 0) });
        if(key=="back" && row.Children.Count==0)
        {
            var arrow=new System.Windows.Shapes.Path{
                Data=System.Windows.Media.Geometry.Parse("M 18,3 L 7,12 L 18,21 M 7,12 L 25,12"),
                Stretch=System.Windows.Media.Stretch.Uniform, Width=size, Height=size,
                Stroke=CenterChrome.Text, StrokeThickness=2.6, StrokeStartLineCap=System.Windows.Media.PenLineCap.Round,
                StrokeEndLineCap=System.Windows.Media.PenLineCap.Round, StrokeLineJoin=System.Windows.Media.PenLineJoin.Round,
                Margin=new Thickness(0,0,9,0)
            };
            row.Children.Add(arrow);
        }
        if(row.Children.Count>0)System.Windows.Media.RenderOptions.SetBitmapScalingMode(row.Children[0],System.Windows.Media.BitmapScalingMode.HighQuality);
        var label=new TextBlock { Text=caption, VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap };
        Grid.SetColumn(label,1);row.Children.Add(label);
        return row;
    }

    internal static void Decorate(Button button, string key, string caption, int size = 27)
    {
        button.Content = Content(key, caption, size);
        System.Windows.Automation.AutomationProperties.SetName(button, caption);
    }

    // Keep icons when an existing button changes its caption (start/stop, connect/disconnect).
    internal static void Track(Button button, string key)
    {
        var property=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty,typeof(Button));
        EventHandler change=(_,_)=>{if(button.Content is string caption) Decorate(button,key,caption);};
        property.AddValueChanged(button,change);
        button.Unloaded+=(_,_)=>property.RemoveValueChanged(button,change);
        if(button.Content is string caption) Decorate(button,key,caption);
    }

    internal static void WindowIcon(Window window, string key)
    {
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "icons", key + ".png")))
            window.Icon = Load(key);
    }
}
