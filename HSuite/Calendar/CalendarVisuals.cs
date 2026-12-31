using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Shapes;

namespace H.Calendar;
/// <summary>Calendar-only glass components. H.UI owns the background, native backdrop,
/// theme update and dynamic primary/rim/surface resources.</summary>
public static class CalendarVisuals
{
    public const string Ink = "#F5FCFF", Muted = "#D6E8F2", DeepInk = "#0B2535", HolidayInk = "#FFD6DD";
    static SolidColorBrush ColorBrush(string value) => new((Color)ColorConverter.ConvertFromString(value));
    public static bool Dark { get; } = UseDark();
    static bool UseDark()
    {
        if(Environment.GetCommandLineArgs().Contains("--light"))return false;
        if(Environment.GetCommandLineArgs().Contains("--dark"))return true;
        try{return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0) is not 1;}
        catch(Exception ex) when(ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException){return true;}
    }
    // Resolution-independent calendar tile, rendered directly at monitor DPI.
    public static FrameworkElement Brand()
    {
        var art=new Grid{Width=48,Height=48,Margin=new Thickness(0,0,10,0),FlowDirection=FlowDirection.LeftToRight};
        var frame=new Border{CornerRadius=new CornerRadius(13),BorderThickness=new Thickness(1),Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#247F89"),(Color)ColorConverter.ConvertFromString("#243E69"),45)};
        frame.SetResourceReference(Border.BorderBrushProperty,"CalendarRim");art.Children.Add(frame);
        var icon=new System.Windows.Shapes.Path{Width=30,Height=30,Stretch=Stretch.Uniform,Stroke=Brushes.White,StrokeThickness=1.8,StrokeLineJoin=PenLineJoin.Round,Data=Geometry.Parse("M3 5 H21 V22 H3 Z M3 10 H21 M7 2 V8 M17 2 V8 M7 14 H9 M12 14 H14 M17 14 H19 M7 18 H9 M12 18 H14 M17 18 H19")};
        art.Children.Add(icon);return art;
    }
    public static void Apply(Window window)
    {
        var resources=window.Resources;
        resources["CalendarEventDot"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Dark?"#82F0DC":"#00695F");
        resources["CalendarInk"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Dark?Ink:"#142F45");
        resources["CalendarMuted"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Dark?Muted:"#36546A");
        resources["CalendarDeepInk"]=SystemParameters.HighContrast?SystemColors.HighlightTextBrush:ColorBrush(DeepInk);
        resources["CalendarHolidayInk"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Dark?HolidayInk:"#922447");
        resources["CalendarRim"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Dark?"#729EBCCD":"#819CB1");
        resources["CalendarControl"]=SystemParameters.HighContrast?SystemColors.WindowBrush:ColorBrush(Dark?"#A3132637":"#E5F6FDFF");
        resources["CalendarHover"]=SystemParameters.HighContrast?SystemColors.HighlightBrush:ColorBrush(Dark?"#25FFFFFF":"#2500695F");
        resources["CalendarPressed"]=SystemParameters.HighContrast?SystemColors.HighlightBrush:ColorBrush("#25000000");
        resources["CalendarHoliday"]=SystemParameters.HighContrast?SystemColors.WindowBrush:ColorBrush(Dark?"#663F1424":"#FCE7EC");
        resources["CalendarToday"]=SystemParameters.HighContrast?SystemColors.WindowBrush:ColorBrush(Dark?"#6D103C48":"#CBEDEA");
        resources["CalendarSurface"]=SystemParameters.HighContrast?SystemColors.WindowBrush:new LinearGradientBrush(
            new GradientStopCollection{new((Color)ColorConverter.ConvertFromString(Dark?"#8217293D":"#F7FAFDFF"),0),new((Color)ColorConverter.ConvertFromString(Dark?"#6A15233A":"#ECF4FB"),.72),new((Color)ColorConverter.ConvertFromString(Dark?"#501C3147":"#DDE8F3"),1)},90);
        var dict=(ResourceDictionary)XamlReader.Parse("""
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style x:Key="CalendarText" TargetType="TextBlock"><Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/></Style>
  <Style x:Key="CalendarSecondary" TargetType="TextBlock"><Setter Property="Foreground" Value="{DynamicResource CalendarMuted}"/></Style>
  <Style x:Key="CalendarButton" TargetType="Button">
    <Setter Property="Background" Value="{DynamicResource CalendarControl}"/><Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource CalendarRim}"/><Setter Property="BorderThickness" Value="1"/>
    <Setter Property="Padding" Value="11,6"/><Setter Property="MinHeight" Value="40"/><Setter Property="Margin" Value="3"/>
    <Setter Property="FontSize" Value="14"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="frame" CornerRadius="12" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" SnapsToDevicePixels="True">
            <Grid>
              <Border x:Name="shine" CornerRadius="11" BorderThickness="1,1,1,0" BorderBrush="#42FFFFFF" IsHitTestVisible="False"/>
              <Border x:Name="hover" CornerRadius="11" Background="Transparent" IsHitTestVisible="False"/>
              <ContentPresenter RecognizesAccessKey="True" Margin="{TemplateBinding Padding}" HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="hover" Property="Background" Value="{DynamicResource CalendarHover}"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="hover" Property="Background" Value="{DynamicResource CalendarPressed}"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="frame" Property="BorderBrush" Value="{DynamicResource PrimaryBrush}"/><Setter TargetName="frame" Property="BorderThickness" Value="2"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="frame" Property="Opacity" Value=".62"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key="CalendarDay" TargetType="Button" BasedOn="{StaticResource CalendarButton}">
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="dayFrame" Background="Transparent" BorderThickness="1" BorderBrush="Transparent" CornerRadius="12">
            <ContentPresenter RecognizesAccessKey="True" HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="dayFrame" Property="Background" Value="{DynamicResource CalendarHover}"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="dayFrame" Property="Background" Value="{DynamicResource CalendarPressed}"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="dayFrame" Property="BorderBrush" Value="{DynamicResource CalendarInk}"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="dayFrame" Property="Opacity" Value=".62"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key="CalendarPrimary" TargetType="Button" BasedOn="{StaticResource CalendarButton}">
    <Setter Property="Background" Value="{DynamicResource PrimaryBrush}"/><Setter Property="Foreground" Value="{DynamicResource CalendarDeepInk}"/><Setter Property="FontWeight" Value="SemiBold"/>
  </Style>
  <Style x:Key="CalendarInput" TargetType="TextBox">
    <Setter Property="Background" Value="{DynamicResource CalendarControl}"/><Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource CalendarRim}"/><Setter Property="Padding" Value="9,6"/><Setter Property="CaretBrush" Value="{DynamicResource CalendarInk}"/>
    <Style.Triggers><Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter Property="BorderBrush" Value="{DynamicResource PrimaryBrush}"/></Trigger></Style.Triggers>
  </Style>
  <Style x:Key="CalendarList" TargetType="ListBox">
    <Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/><Setter Property="Background" Value="{DynamicResource CalendarControl}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource CalendarRim}"/><Setter Property="Padding" Value="5"/>
  </Style>
</ResourceDictionary>
""");
        resources.MergedDictionaries.Add(dict);
        if(SystemParameters.HighContrast)
        {
            resources["SuiteCard"]=SystemColors.WindowBrush;resources["CalendarRim"]=SystemColors.WindowTextBrush;
            resources["PrimaryBrush"]=SystemColors.HighlightBrush;
        }
    }
    public static string DayStyle(bool selected,bool today,bool holiday) => selected?"CalendarPrimary":"CalendarButton";
    public static string DayBackground(bool selected,bool today,bool holiday) => selected?"PrimaryBrush":today?"CalendarToday":holiday?"CalendarHoliday":"CalendarControl";
    public static string DayInk(bool selected,bool holiday)=>selected?"CalendarDeepInk":holiday?"CalendarHolidayInk":"CalendarInk";
    public static double Contrast(string first,string second)
    {
        static double Lum(Color c) {static double L(byte n){var v=n/255d;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}return .2126*L(c.R)+.7152*L(c.G)+.0722*L(c.B);}
        var a=Lum((Color)ColorConverter.ConvertFromString(first));var b=Lum((Color)ColorConverter.ConvertFromString(second));return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
    }
}
