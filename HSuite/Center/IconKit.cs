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
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "icons", key + ".png")))
            row.Children.Add(new Image { Source = Load(key), Width = size, Height = size, Margin = new Thickness(0, 0, 10, 0) });
        row.Children.Add(new TextBlock { Text = caption, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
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
