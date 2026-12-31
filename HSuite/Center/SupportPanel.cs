using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace H.Center;

/// <summary>Voluntary offline donation details, published with the developer's explicit permission.
/// No payment collection, browser hand-off, network transmission, or automatic clipboard access.</summary>
internal static class SupportPanel
{
    internal const string CardNumber = "6219861905370614";
    internal const string Recipient = "حامد مومن";
    internal const string Bank = "بلو";
    internal const string Title = "حمایت از توسعه";
    internal static string DisplayNumber => string.Join("  ", CardNumber[0..4], CardNumber[4..8], CardNumber[8..12], CardNumber[12..16]);

    internal static Expander Build(Action<string>? copy = null)
    {
        copy ??= Clipboard.SetText;
        var header = new TextBlock { Text = Title, Foreground = CenterChrome.Text, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 9, 6, 9) };
        var shell = new Expander { Header = header, Foreground = CenterChrome.Text, IsExpanded = false, Margin = new Thickness(0, 6, 0, 8) };
        AutomationProperties.SetName(shell, Title);
        var panel = new StackPanel { Margin = new Thickness(6, 10, 6, 4) };
        TextBlock AddText(string text, double size, bool muted = false)
        {
            var block = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
                Foreground = muted ? CenterChrome.Muted : CenterChrome.Text, Margin = new Thickness(3, 3, 3, 7) };
            panel.Children.Add(block);
            return block;
        }
        AddText("اگر از مجموعه رضایت دارید، می‌توانید به‌صورت کاملاً اختیاری از ادامهٔ توسعه حمایت کنید.", 14, true);
        AddText("صاحب کارت: " + Recipient + " • بانک: " + Bank, 16);
        var digits = new TextBox { Text = DisplayNumber,
            IsReadOnly = true, FlowDirection = FlowDirection.LeftToRight, TextAlignment = TextAlignment.Center,
            FontSize = 18, MinHeight = 44, Foreground=CenterChrome.Text, Background=CenterChrome.Surface, BorderBrush=CenterChrome.Rim, Margin = new Thickness(3, 4, 3, 7) };
        AutomationProperties.SetName(digits, "شماره کارت حمایت مالی");
        panel.Children.Add(digits);
        var button = new Button { MinHeight = 44, Margin = new Thickness(3, 2, 3, 2),
            HorizontalContentAlignment = HorizontalAlignment.Stretch };
        IconKit.Decorate(button, "clipboard", "کپی شماره کارت", 23);
        panel.Children.Add(button);
        var status = AddText("", 13, true);
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        button.Click += (_, _) =>
        {
            try { copy(CardNumber); status.Text = "شماره کارت کپی شد."; }
            catch (System.Runtime.InteropServices.ExternalException) { status.Text = "کلیپ‌بورد در دسترس نیست؛ دوباره تلاش کنید."; }
            (UIElementAutomationPeer.FromElement(status) ?? UIElementAutomationPeer.CreatePeerForElement(status))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        };
        AddText("حمایت کاملاً اختیاری است و قابلیتی را قفل یا باز نمی‌کند؛ پرداخت از داخل برنامه انجام نمی‌شود.", 13, true);
        shell.Content = panel;
        return shell;
    }

    internal static void Verify()
    {
        string? copied = null;
        int calls = 0;
        var panel = Build(value => { calls++; if(calls==1) throw new System.Runtime.InteropServices.ExternalException("Clipboard busy"); copied=value; });
        if (panel.IsExpanded || copied != null || calls != 0) throw new InvalidOperationException("Support must be collapsed and passive by default.");
        var content = (StackPanel)panel.Content;
        var number = System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<TextBox>(content.Children));
        var groups = number.Text.Split("  ", StringSplitOptions.None);
        if (groups.Length!=4 || System.Linq.Enumerable.Any(groups,g=>g.Length!=4) || string.Concat(groups)!=CardNumber ||
            number.Text!=DisplayNumber || !number.IsReadOnly || number.FlowDirection != FlowDirection.LeftToRight ||
            AutomationProperties.GetName(number)!="شماره کارت حمایت مالی")
            throw new InvalidOperationException("Support card formatting/accessibility failed.");
        panel.IsExpanded=true;panel.IsExpanded=false;
        if(calls!=0)throw new InvalidOperationException("Expanding support must not write to clipboard.");
        var button = System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<Button>(content.Children));
        if (AutomationProperties.GetName(button) != "کپی شماره کارت" || !button.Focusable) throw new InvalidOperationException("Support copy accessibility failed.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(calls!=1 || copied!=null || !System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<TextBlock>(content.Children),b=>b.Text.Contains("کلیپ‌بورد در دسترس نیست")))
            throw new InvalidOperationException("Clipboard busy safe failure.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (calls!=2 || copied!=CardNumber) throw new InvalidOperationException("Explicit copy retry failed.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(calls!=3 || copied!=CardNumber) throw new InvalidOperationException("Repeated explicit copy failed.");
    }
}