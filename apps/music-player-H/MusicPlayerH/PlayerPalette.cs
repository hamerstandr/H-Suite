using System.Windows;
using System.Windows.Media;

namespace MusicPlayerH;

internal static class PlayerPalette
{
    internal static bool Dark { get; } = UseDark();

    private static bool UseDark()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Length >= 3 && args[1].StartsWith("--test-", StringComparison.Ordinal))
            return args.Last() != "--light";
        try
        {
            return Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 0) is not 1;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            return true;
        }
    }

    internal static void Install(ResourceDictionary resources)
    {
        H.UI.SuiteControls.ApplyPalette(resources,Dark);
        void Set(string key, string dark, string light, Brush accessible)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Dark ? dark : light));
            brush.Freeze();
            resources[key] = SystemParameters.HighContrast ? accessible : brush;
        }
        Set("UiText", "#F6FAFF", "#142F45", SystemColors.WindowTextBrush);
        Set("UiMuted", "#CBDFEF", "#36546A", SystemColors.WindowTextBrush);
        Set("UiPanel", "#F21B314B", "#F5FAFDFF", SystemColors.WindowBrush);
        Set("UiRim", "#678FC4DE", "#8092B4CA", SystemColors.WindowTextBrush);
        Set("UiInk", "#F5FAFF", "#123952", SystemColors.ControlTextBrush);
        Set("UiButton", "#304D68", "#DFEDF6", SystemColors.ControlBrush);
        Set("UiHover", "#385F79", "#C7E5F4", SystemColors.ControlBrush);
        Set("UiPressed", "#25445E", "#AAD6EA", SystemColors.ControlBrush);
        Set("UiSelected", "#294D64", "#CAE9EC", SystemColors.WindowBrush);
        Set("UiAccent", "#82F0DC", "#00695F", SystemColors.WindowTextBrush);
        Set("UiPlay", "#86EBDD", "#006D68", SystemColors.HighlightBrush);
        Set("UiPlayInk", "#073636", "#FFFFFF", SystemColors.HighlightTextBrush);
        Set("UiDanger", "#FFC3CF", "#922447", SystemColors.ControlTextBrush);
        Set("UiRemove", "#593444", "#FCE7EC", SystemColors.ControlBrush);
    }
}
