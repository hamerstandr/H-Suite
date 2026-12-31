using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace H.Center;
internal static class TypographySmoke
{
    internal static void Run(Application app)
    {
        H.UI.Glass.Install();
        var family=new FontFamily(new Uri("pack://application:,,,/"),"/H.UI;component/Fonts/#Vazirmatn");
        const string sample="سلام فارسی، پ چ ژ گ، ۱۲۳۴۵۶۷۸۹۰";
        foreach(var weight in new[]{FontWeights.Normal,FontWeights.Medium,FontWeights.SemiBold,FontWeights.Bold})
        {
            var face=new Typeface(family,FontStyles.Normal,weight,FontStretches.Normal);
            if(!face.TryGetGlyphTypeface(out var glyph)||!glyph.FontUri.ToString().Contains("vazirmatn",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Vazirmatn resolved to fallback: "+weight);
            if(sample.Any(c=>!glyph.CharacterToGlyphMap.ContainsKey(c)))throw new InvalidOperationException("Persian glyph coverage");
        }
        var web=H.UI.Typography.ApplyWebFont("<style>body{color:black}</style>");
        if(!web.Contains("data:font/ttf;base64,")||!web.Contains("font-family:Vazirmatn"))throw new InvalidOperationException("Web font");
        foreach(var dark in new[]{false,true})
        foreach(var rtl in new[]{false,true})
        {
            H.UI.SuiteControls.ApplyPalette(app.Resources,dark);
            var panel=new StackPanel();
            var tabs=new TabControl{Height=120};
            tabs.Items.Add(new TabItem{Header="دانلودها",Content=new TextBlock{Text="دانلودهای کامل‌شده"}});
            tabs.Items.Add(new TabItem{Header="تنظیمات",Content=new TextBlock{Text="تنظیمات برنامه"}});
            panel.Children.Add(tabs);
            var input=new TextBox{Text=sample,FontSize=16,Padding=new Thickness(8,4,8,4),MinHeight=38,VerticalContentAlignment=VerticalAlignment.Center};
            panel.Children.Add(input);
            var scroll=new ScrollViewer{Height=120,Width=250,HorizontalScrollBarVisibility=ScrollBarVisibility.Visible,VerticalScrollBarVisibility=ScrollBarVisibility.Visible,Content=new Border{Width=800,Height=600}};
            panel.Children.Add(scroll);
            var window=new Window{Width=490,Height=360,Content=panel,FlowDirection=rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight,FontFamily=H.UI.Typography.Default,ShowInTaskbar=false};
            window.Show();window.UpdateLayout();
            try
            {
                var tab=(TabItem)tabs.Items[0];
                tab.ApplyTemplate();if(tab.Template.FindName("Rim",tab) is not Border border||border.CornerRadius.TopLeft!=9)throw new InvalidOperationException("Missing shared pill tab");
                tabs.SelectedIndex=1;window.UpdateLayout();
                if(!((TabItem)tabs.Items[1]).IsSelected)throw new InvalidOperationException("Tab navigation");
                ValidateTabChrome(tabs);
                if(!input.FontFamily.Source.Contains("Vazirmatn")||input.GetRectFromCharacterIndex(0).IsEmpty||input.GetRectFromCharacterIndex(sample.Length-1).IsEmpty)
                    throw new InvalidOperationException("Persian text not laid out");
                var formatted=new FormattedText(sample,CultureInfo.GetCultureInfo("fa-IR"),input.FlowDirection,new Typeface(input.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),input.FontSize,Brushes.Black,1);
                if(formatted.Height>input.ActualHeight-input.Padding.Top-input.Padding.Bottom)throw new InvalidOperationException("Clipped Persian line");
                foreach(var orientation in new[]{Orientation.Vertical,Orientation.Horizontal})
                {
                    var bar=Descendants<ScrollBar>(scroll).First(b=>b.Orientation==orientation);
                    bar.ApplyTemplate();
                    if(bar.Template.FindName("PART_Track",bar) is not Track track||track.Thumb.ActualWidth<=0||track.Thumb.ActualHeight<=0)throw new InvalidOperationException("Scrollbar track geometry");
                    if(track.IsDirectionReversed!=(orientation==Orientation.Vertical))throw new InvalidOperationException("Scrollbar direction");
                }
                scroll.ScrollToVerticalOffset(60);scroll.ScrollToHorizontalOffset(50);window.UpdateLayout();
                if(scroll.VerticalOffset<50||scroll.HorizontalOffset<40)throw new InvalidOperationException("Scrollbar movement");
                Console.WriteLine($"Vazirmatn + tabs + horizontal/vertical scroll: dark={dark}, rtl={rtl} PASS");
            }
            finally{window.Close();}
        }
        // Exercise the shared native template in both palettes, all four placements,
        // narrow/desktop widths and a compact multi-tab bank. Selection is real WPF state.
        foreach(var dark in new[]{false,true})
        foreach(var rtl in new[]{false,true})
        foreach(var dock in new[]{Dock.Top,Dock.Bottom,Dock.Left,Dock.Right})
        foreach(var width in new[]{380d,900d})
        {
            H.UI.SuiteControls.ApplyPalette(app.Resources,dark);
            var tabs=new TabControl{TabStripPlacement=dock,FlowDirection=rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight};
            for(int i=0;i<4;i++)tabs.Items.Add(new TabItem{Header=new[]{"دانلود","تنظیمات","رسانه","ابزارها"}[i],Content=new TextBlock{Text="محتوای آزمون "+i}});
            var window=new Window{Width=width,Height=420,Content=tabs,FlowDirection=FlowDirection.LeftToRight,FontFamily=H.UI.Typography.Default,ShowInTaskbar=false,Opacity=0,Left=-10000,Top=-10000,WindowStartupLocation=WindowStartupLocation.Manual};
            window.Show();window.UpdateLayout();
            try{
                foreach(var index in new[]{0,3,1})
                {
                    tabs.SelectedIndex=index;window.UpdateLayout();
                    ValidateTabChrome(tabs);
                    if(tabs.Template.FindName("TabRail",tabs) is not Border rail || DockPanel.GetDock(rail)!=dock ||
                       tabs.Template.FindName("PART_SelectedContentHost",tabs) is not ContentPresenter host || host.ActualHeight<90 || host.ActualWidth<120)
                        throw new InvalidOperationException("Tab rail placement or content bounds");
                    var railPosition=rail.TranslatePoint(new Point(rail.ActualWidth/2,rail.ActualHeight/2),window);
                    var contentPosition=host.TranslatePoint(new Point(host.ActualWidth/2,host.ActualHeight/2),window);
                    if((dock==Dock.Left && (railPosition.X<contentPosition.X)==rtl) ||
                       (dock==Dock.Right && (railPosition.X>contentPosition.X)==rtl) ||
                       (dock==Dock.Top && railPosition.Y>=contentPosition.Y) ||
                       (dock==Dock.Bottom && railPosition.Y<=contentPosition.Y))throw new InvalidOperationException("Flow-mirrored placement");
                    foreach(TabItem tab in tabs.Items)
                    {
                        if(tab.ActualHeight<32 || tab.ActualWidth<40)
                            throw new InvalidOperationException("Tab hit target"); 
                    }
                }
                Console.WriteLine($"Native shared tab matrix: light={!dark}, rtl={rtl}, placement={dock}, width={width} PASS");
            }
            finally{window.Close();}
        }
        // Long, mixed Persian/Latin captions must retain natural width instead
        // of being compressed. Overflow remains reachable through the native rail.
        foreach(var rtl in new[]{false,true})
        foreach(var dark in new[]{false,true})
        {
            H.UI.SuiteControls.ApplyPalette(app.Resources,dark);
            var tabs=new TabControl{FlowDirection=rtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight};
            foreach(var label in new[]{"H Suite","تنظیمات پیشرفتهٔ ارتباط شبکه", "تنظیمات مرورگر و افزونه‌ها", "گزارش کامل ترافیک زنده", "دانلودهای تکمیل‌شده و فایل‌ها", "تنظیمات برنامه"})
                tabs.Items.Add(new TabItem{Header=label,Content=new TextBlock{Text=label}});
            var window=new Window{Width=360,Height=420,Content=tabs,ShowInTaskbar=false,Opacity=0,Left=-10000,Top=-10000,WindowStartupLocation=WindowStartupLocation.Manual};
            window.Show();window.UpdateLayout();
            try
            {
                if(tabs.Template.FindName("HeaderScroll",tabs) is not ScrollViewer rail || rail.ScrollableWidth<=0)
                    throw new InvalidOperationException("Expected horizontal overflow rail");
                var widths=tabs.Items.Cast<TabItem>().Select(t=>t.ActualWidth).ToArray();
                if(widths.Max()-widths.Min()<30)throw new InvalidOperationException("Tab widths are not content driven");
                foreach(TabItem tab in tabs.Items)
                {
                    var header=(ContentPresenter)tab.Template.FindName("HeaderPresenter",tab);
                    var text=new FormattedText((string)tab.Header,CultureInfo.GetCultureInfo("fa-IR"),tab.FlowDirection,
                        new Typeface(tab.FontFamily,tab.FontStyle,tab.FontWeight,tab.FontStretch),tab.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(tab).PixelsPerDip);
                    if(header.ActualWidth+2<text.WidthIncludingTrailingWhitespace)
                        throw new InvalidOperationException("Long caption clipped: "+tab.Header);
                    tabs.SelectedItem=tab;
                    window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                    window.UpdateLayout();
                    var viewport=rail.Template.FindName("PART_ScrollContentPresenter",rail) as ScrollContentPresenter;
                    if(viewport==null)throw new InvalidOperationException("Missing tab viewport");
                    var bounds=tab.TransformToAncestor(viewport).TransformBounds(new Rect(new Point(),tab.RenderSize));
                    if(bounds.Left < -2 || bounds.Right > viewport.ActualWidth+2)
                        throw new InvalidOperationException("Selected tab is outside the visible rail: "+tab.Header);
                }
                Console.WriteLine($"Natural caption width and selected tab scroll: dark={dark}, rtl={rtl} PASS");
            }
            finally{window.Close();}
        }
        RemoteWizardSmoke.Run(app);
    }
    private static void ValidateTabChrome(TabControl tabs)
    {
        foreach(TabItem tab in tabs.Items)
        {
            tab.ApplyTemplate();
            if(tab.Template.FindName("Rim",tab) is not Border rim ||
               tab.Template.FindName("SelectedMarker",tab) is not Border marker ||
               tab.Template.FindName("FocusRing",tab) is not Border focus || focus.Margin.Left<2 || focus.BorderBrush is not SolidColorBrush focusBrush ||
               rim.Background is not SolidColorBrush bg || tab.Foreground is not SolidColorBrush fg ||
               marker.Visibility!=(tab.IsSelected?Visibility.Visible:Visibility.Collapsed) ||
               Contrast(bg.Color,fg.Color)<4.5 || Contrast(bg.Color,focusBrush.Color)<3.0)
                throw new InvalidOperationException("Selected marker, palette contrast or focus treatment");
            if(tab.Template.FindName("HeaderPresenter",tab) is not ContentPresenter header || header.ActualWidth<10 || header.ActualHeight<10)
                throw new InvalidOperationException("Clipped tab header");
        }
    }
    private static double Contrast(Color a,Color b)
    {
        static double L(Color c){static double V(byte n){var v=n/255d;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}return .2126*V(c.R)+.7152*V(c.G)+.0722*V(c.B);}
        var first=L(a);var second=L(b);return (Math.Max(first,second)+.05)/(Math.Min(first,second)+.05);
    }
    private static System.Collections.Generic.IEnumerable<T> Descendants<T>(DependencyObject root) where T:DependencyObject
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var c=VisualTreeHelper.GetChild(root,i);if(c is T t)yield return t;foreach(var d in Descendants<T>(c))yield return d;}
    }
}
