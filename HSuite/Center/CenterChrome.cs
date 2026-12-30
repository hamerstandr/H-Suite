using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;

namespace H.Center;

// Shared visual language for every Center window. The existing glass service
// still owns the User theme choice and DWM lifecycle.
internal static class CenterChrome
{
    static Brush ColorBrush(string value)
    {
        var b=(Brush)new BrushConverter().ConvertFromString(value)!;b.Freeze();return b;
    }
    static bool High=>SystemParameters.HighContrast;
    internal static Brush Text=>High?SystemColors.WindowTextBrush:ColorBrush("#F3FAFF");
    internal static Brush Muted=>High?SystemColors.WindowTextBrush:ColorBrush("#C7DAEA");
    internal static Brush Surface=>High?SystemColors.WindowBrush:ColorBrush("#E420304C");
    internal static Brush Alt=>High?SystemColors.WindowBrush:ColorBrush("#DD304D64");
    internal static Brush Rim=>High?SystemColors.WindowTextBrush:ColorBrush("#729EBCCD");
    static Brush ButtonFill=>High?SystemColors.ControlBrush:ColorBrush("#BF29465E");

    internal static void Install(Application app)
    {
        var buttons=new Style(typeof(Button));
        buttons.Setters.Add(new Setter(Control.BackgroundProperty,ButtonFill));
        buttons.Setters.Add(new Setter(Control.ForegroundProperty,High?SystemColors.ControlTextBrush:Text));
        buttons.Setters.Add(new Setter(Control.BorderBrushProperty,Rim));
        buttons.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(1)));
        buttons.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(12,9,12,9)));
        buttons.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(3)));
        buttons.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,44d));
        buttons.Setters.Add(new Setter(Control.FontSizeProperty,14d));
        buttons.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
        var border=new FrameworkElementFactory(typeof(Border),"Rim");
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        border.AppendChild(presenter);
        var template=new ControlTemplate(typeof(Button)){VisualTree=border};
        void Trigger(DependencyProperty property, object value, Brush brush)
        {
            var t=new Trigger{Property=property,Value=value};
            t.Setters.Add(new Setter(Border.BackgroundProperty,brush,"Rim"));template.Triggers.Add(t);
        }
        Trigger(UIElement.IsMouseOverProperty,true,High?SystemColors.HighlightBrush:ColorBrush("#456C8D"));
        Trigger(System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty,true,High?SystemColors.HighlightBrush:ColorBrush("#377478"));
        var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};
        focus.Setters.Add(new Setter(Border.BorderBrushProperty,High?SystemColors.HighlightBrush:ColorBrush("#8AF7EC"),"Rim"));
        focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Rim"));template.Triggers.Add(focus);
        var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty,High?1d:.57d));template.Triggers.Add(disabled);
        buttons.Setters.Add(new Setter(Control.TemplateProperty,template));
        app.Resources[typeof(Button)]=buttons;
        var textboxes=new Style(typeof(TextBox));
        textboxes.Setters.Add(new Setter(Control.BackgroundProperty,Surface));
        textboxes.Setters.Add(new Setter(Control.ForegroundProperty,Text));
        textboxes.Setters.Add(new Setter(Control.BorderBrushProperty,Rim));
        textboxes.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10)));
        textboxes.Setters.Add(new Setter(TextBox.CaretBrushProperty,Text));
        textboxes.Setters.Add(new Setter(Control.MinHeightProperty,40d));
        var focused=new Trigger{Property=UIElement.IsKeyboardFocusWithinProperty,Value=true};
        focused.Setters.Add(new Setter(Control.BorderBrushProperty,High?SystemColors.HighlightBrush:ColorBrush("#8AF7EC")));
        textboxes.Triggers.Add(focused);
        app.Resources[typeof(TextBox)]=textboxes;
    }

    internal static void Window(Window win,string icon)
    {
        win.FlowDirection=FlowDirection.RightToLeft;
        win.Language=System.Windows.Markup.XmlLanguage.GetLanguage("fa-IR");
        win.FontFamily=new FontFamily("Segoe UI, Tahoma");
        win.Foreground=Text;win.Background=Surface;
        win.UseLayoutRounding=true;win.SnapsToDevicePixels=true;
        IconKit.WindowIcon(win,icon);
        H.UI.Glass.Attach(win,true);
        // Taskbar gets the same per-tool icon via Window.Icon; no duplicate shortcuts.
        win.TaskbarItemInfo=new TaskbarItemInfo{Description=win.Title};
        win.Loaded+=(_,_)=>win.TaskbarItemInfo.Description=win.Title;
    }

    internal static Border Card(UIElement body)=>new()
    {
        Child=body,Padding=new Thickness(13),Margin=new Thickness(0,0,0,12),
        Background=Surface,BorderBrush=Rim,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15)
    };

    internal static FrameworkElement Heading(string icon,string title,int size)
    {
        var row=IconKit.Content(icon,title,size+6);
        if(row is Grid grid && grid.Children[grid.Children.Count-1] is TextBlock t){
            t.FontSize=size;t.FontWeight=FontWeights.SemiBold;t.Foreground=Text;
        }
        row.Margin=new Thickness(3,3,3,9);return row;
    }

    internal static Style ColumnHeader()
    {
        var style=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
        style.Setters.Add(new Setter(Control.BackgroundProperty,Alt));
        style.Setters.Add(new Setter(Control.ForegroundProperty,Text));
        style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty,Rim));
        return style;
    }
}
