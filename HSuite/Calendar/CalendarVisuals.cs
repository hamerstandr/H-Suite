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
    public static void Apply(Window window)
    {
        var resources=window.Resources;
        resources["CalendarInk"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Ink);
        resources["CalendarMuted"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(Muted);
        resources["CalendarDeepInk"]=SystemParameters.HighContrast?SystemColors.HighlightTextBrush:ColorBrush(DeepInk);
        resources["CalendarHolidayInk"]=SystemParameters.HighContrast?SystemColors.WindowTextBrush:ColorBrush(HolidayInk);
        resources["CalendarControl"]=SystemParameters.HighContrast?SystemColors.WindowBrush:ColorBrush("#A3132637");
        resources["CalendarHover"]=SystemParameters.HighContrast?SystemColors.HighlightBrush:ColorBrush("#25FFFFFF");
        resources["CalendarPressed"]=SystemParameters.HighContrast?SystemColors.HighlightBrush:ColorBrush("#25000000");
        resources["CalendarHoliday"]=SystemParameters.HighContrast?SystemColors.WindowBrush:ColorBrush("#663F1424");
        resources["CalendarToday"]=SystemParameters.HighContrast?SystemColors.WindowBrush:ColorBrush("#6D103C48");
        resources["CalendarSurface"]=SystemParameters.HighContrast?SystemColors.WindowBrush:new LinearGradientBrush(
            new GradientStopCollection{new((Color)ColorConverter.ConvertFromString("#8217293D"),0),new((Color)ColorConverter.ConvertFromString("#6A15233A"),.72),new((Color)ColorConverter.ConvertFromString("#501C3147"),1)},90);
        var dict=(ResourceDictionary)XamlReader.Parse("""
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <Style x:Key="CalendarText" TargetType="TextBlock"><Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/></Style>
  <Style x:Key="CalendarSecondary" TargetType="TextBlock"><Setter Property="Foreground" Value="{DynamicResource CalendarMuted}"/></Style>
  <Style x:Key="CalendarButton" TargetType="Button">
    <Setter Property="Background" Value="{DynamicResource CalendarControl}"/><Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource SuiteRim}"/><Setter Property="BorderThickness" Value="1"/>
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
  <Style x:Key="CalendarPrimary" TargetType="Button" BasedOn="{StaticResource CalendarButton}">
    <Setter Property="Background" Value="{DynamicResource PrimaryBrush}"/><Setter Property="Foreground" Value="{DynamicResource CalendarDeepInk}"/><Setter Property="FontWeight" Value="SemiBold"/>
  </Style>
  <Style x:Key="CalendarInput" TargetType="TextBox">
    <Setter Property="Background" Value="{DynamicResource CalendarControl}"/><Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource SuiteRim}"/><Setter Property="Padding" Value="9,6"/><Setter Property="CaretBrush" Value="{DynamicResource CalendarInk}"/>
    <Style.Triggers><Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter Property="BorderBrush" Value="{DynamicResource PrimaryBrush}"/></Trigger></Style.Triggers>
  </Style>
  <Style x:Key="CalendarList" TargetType="ListBox">
    <Setter Property="Foreground" Value="{DynamicResource CalendarInk}"/><Setter Property="Background" Value="{DynamicResource CalendarControl}"/>
    <Setter Property="BorderBrush" Value="{DynamicResource SuiteRim}"/><Setter Property="Padding" Value="5"/>
  </Style>
</ResourceDictionary>
""");
        resources.MergedDictionaries.Add(dict);
        if(SystemParameters.HighContrast)
        {
            resources["SuiteCard"]=SystemColors.WindowBrush;resources["SuiteRim"]=SystemColors.WindowTextBrush;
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
