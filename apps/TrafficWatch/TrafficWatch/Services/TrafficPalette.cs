using System;
using System.Windows;
using System.Windows.Media;
namespace TrafficWatch.Services
{
    // Single palette for every TrafficWatch surface; native Windows high contrast
    // and light/dark preference stay authoritative. No user settings are changed.
    internal static class TrafficPalette
    {
        internal static bool Dark
        {
            get
            {
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--light")>=0)return false;
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--dark")>=0)return true;
                try{return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0) is not 1;}
                catch{return true;}
            }
        }
        internal static SolidColorBrush Brush(string value)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        internal static void Apply(ResourceDictionary resources,bool transparency=false)
        {
            bool dark=Dark, high=SystemParameters.HighContrast;
            H.UI.SuiteControls.ApplyPalette(resources,dark);
            void Pair(string key,string night,string day,Brush accessible)=>resources[key]=high?accessible:Brush(dark?night:day);
            Pair("WindowBackground",transparency?"#EE142237":"#FF142237","#FFF0F5FA",SystemColors.WindowBrush);
            Pair("WindowForeground","#FFF1FAFF","#FF142F45",SystemColors.WindowTextBrush);
            Pair("TrafficInk","#FFF1FAFF","#FF142F45",SystemColors.WindowTextBrush);
            Pair("HeaderBackground","#FF243D52","#FFDBEAF5",SystemColors.WindowBrush);
            Pair("TrafficSurface","#FF20384E","#FFF8FCFF",SystemColors.WindowBrush);
            Pair("TrafficFloatingSurface",transparency?"#F320384E":"#FF20384E",transparency?"#F8F8FCFF":"#FFF8FCFF",SystemColors.WindowBrush);
            Pair("TrafficRim","#FF5F8099","#FF8AA6BA",SystemColors.WindowTextBrush);
            Pair("TrafficMuted","#FFC3D7E8","#FF38546A",SystemColors.WindowTextBrush);
            Pair("TrafficAccent","#FF6CEBDD","#FF006D65",SystemColors.WindowTextBrush);
            Pair("TrafficSend","#FFFFACAC","#FF9B2D47",SystemColors.WindowTextBrush);
            Pair("TrafficConnectionGreen","#FF97F8B8","#FF075F30",SystemColors.WindowTextBrush);
            Pair("TrafficConnectionBlue","#FFA9D8FF","#FF174E83",SystemColors.WindowTextBrush);
            Pair("TrafficConnectionAmber","#FFFFDD9B","#FF785100",SystemColors.WindowTextBrush);
            Pair("TrafficControl","#FF29455C","#FFDFEDF6",SystemColors.ControlBrush);
            Pair("TrafficInputFill","#FF14283D","#FFF6FAFD",SystemColors.WindowBrush);
            Pair("TrafficHover","#FF365A70","#FFC7E5F4",SystemColors.HighlightBrush);
            Pair("TrafficPressed","#FF1E354B","#FFAAD6EA",SystemColors.HighlightBrush);
            Pair("TrafficSelected","#FF32665F","#FFCAE9EC",SystemColors.HighlightBrush);
            Pair("TrafficFocus","#FFC0FFF4","#FF00695F",SystemColors.HighlightBrush);
            Pair("TrafficChartGrid","#FF4A6278","#FFC6D6E0",SystemColors.WindowTextBrush);
            Pair("TrafficChartFill","#186CEBDD","#18006D65",Brushes.Transparent);
            Pair("TrafficChartSendFill","#12FFACAC","#129B2D47",Brushes.Transparent);
            Pair("CottonSwabSliderThumb","#FF88FFF4","#FF006D65",SystemColors.HighlightBrush);
            Pair("CottonSwabSliderTrackFill","#FF32CFC2","#FF006D65",SystemColors.HighlightBrush);
            Pair("CottonSwabSliderThumbHover","#FFC0E6FF","#FF00695F",SystemColors.HighlightBrush);
            Pair("CottonSwabSliderThumbPressed","#FF9CA9FC","#FF234E6C",SystemColors.HighlightBrush);
            Pair("CottonSwabSliderTrackBackground","#FF465A6D","#FFB9CBD8",SystemColors.ControlBrush);
            Pair("ContextMenuBackground","#FF20384E","#FFF8FCFF",SystemColors.MenuBrush);
            Pair("ContextMenuBorder","#FF5F8099","#FF8AA6BA",SystemColors.WindowTextBrush);
            Pair("ContextMenuItemBackgroundHover","#FF365A70","#FFC7E5F4",SystemColors.HighlightBrush);
            Pair("ContextMenuItemText","#FFF1FAFF","#FF142F45",SystemColors.MenuTextBrush);
            Pair("ContextMenuItemTextHover","#FFF1FAFF","#FF142F45",SystemColors.HighlightTextBrush);
            Pair("ContextMenuItemTextDisabled","#FF9CB4C8","#FF5B7084",SystemColors.GrayTextBrush);
            Pair("ContextMenuItemGlyph","#FFC3D7E8","#FF38546A",SystemColors.MenuTextBrush);
            Pair("ContextMenuSeparator","#FF5F8099","#FF8AA6BA",SystemColors.WindowTextBrush);
        }
    }
}
