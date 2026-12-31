using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
namespace H.UI;

public static class SuiteControls
{
    public const string DictionaryUri="pack://application:,,,/H.UI;component/SuiteControls.xaml";
    // Do not compress tab captions to fit the rail. If the selected item is
    // outside the viewport (including keyboard/programmatic navigation), reveal it.
    public static readonly DependencyProperty KeepSelectedTabVisibleProperty =
        DependencyProperty.RegisterAttached("KeepSelectedTabVisible", typeof(bool),
            typeof(SuiteControls), new PropertyMetadata(false, OnKeepSelectedTabVisibleChanged));
    public static bool GetKeepSelectedTabVisible(DependencyObject element) =>
        (bool)element.GetValue(KeepSelectedTabVisibleProperty);
    public static void SetKeepSelectedTabVisible(DependencyObject element, bool value) =>
        element.SetValue(KeepSelectedTabVisibleProperty, value);
    private static void OnKeepSelectedTabVisibleChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not TabControl tabs) return;
        if ((bool)e.NewValue) { tabs.Loaded += TabRailLoaded; tabs.SelectionChanged += TabRailSelectionChanged; }
        else { tabs.Loaded -= TabRailLoaded; tabs.SelectionChanged -= TabRailSelectionChanged; }
    }
    private static void TabRailLoaded(object sender, RoutedEventArgs e) => RevealSelectedTab((TabControl)sender);
    private static void TabRailSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(sender, e.OriginalSource)) RevealSelectedTab((TabControl)sender);
    }
    private static void RevealSelectedTab(TabControl tabs)
    {
        tabs.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (!tabs.IsLoaded || !GetKeepSelectedTabVisible(tabs) ||
                tabs.Template?.FindName("HeaderScroll", tabs) is not ScrollViewer rail) return;
            if (rail.ScrollableWidth <= 0 && rail.ScrollableHeight <= 0) return;
            if (tabs.ItemContainerGenerator.ContainerFromItem(tabs.SelectedItem) is TabItem item)
                item.BringIntoView();
        }));
    }
    internal static void Install(bool dark)
    {
        if(Application.Current is not {} app)return;
        // App.xaml may replace the resources created in an Application constructor.
        if(!app.Resources.MergedDictionaries.Any(d=>d.Source?.OriginalString.Contains("H.UI;component/SuiteControls.xaml",StringComparison.OrdinalIgnoreCase)==true))
            app.Resources.MergedDictionaries.Insert(0,new ResourceDictionary{Source=new Uri(DictionaryUri)});
        ApplyPalette(app.Resources,dark);
    }
    public static void ApplyPalette(ResourceDictionary resources,bool dark)
    {
        void Color(string key,string value)=>resources[key]=new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(value));
        Color("SuiteTabFill",dark?"#25394D":"#EEF2F8");Color("SuiteTabInk",dark?"#EDF5FF":"#23314A");
        Color("SuiteTabRim",dark?"#4D6984":"#BCCAE0");Color("SuiteTabHover",dark?"#334B65":"#DFE8F8");
        Color("SuiteTabSelected",dark?"#215B66":"#414397");Color("SuiteTabSelectedInk","#FFFFFF");
        Color("SuiteTabRail",dark?"#182A3D":"#E4EBF5");Color("SuiteTabPanel",dark?"#17293C":"#F3F6FA");
        Color("SuiteTabSelectedRim",dark?"#62C7C5":"#323578");Color("SuiteTabFocus",dark?"#9DE6ED":"#0951A4");
        Color("SuiteTabMarker",dark?"#AAEFE5":"#C6E9FF");
        Color("SuiteScrollThumb",dark?"#8EA8C0":"#64758C");Color("SuiteScrollTrack",dark?"#284D6781":"#2090A4B5");
    }
}
