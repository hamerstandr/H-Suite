using System;
using System.Windows;
using System.Windows.Automation;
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

    internal static Expander Build(Action<string>? copy = null)
    {
        copy ??= Clipboard.SetText;
        var shell = new Expander { Header = Title, IsExpanded = false, Margin = new Thickness(0, 6, 0, 8) };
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
        var digits = new TextBox { Text = string.Join("  ", CardNumber[0..4], CardNumber[4..8], CardNumber[8..12], CardNumber[12..16]),
            IsReadOnly = true, FlowDirection = FlowDirection.LeftToRight, TextAlignment = TextAlignment.Center,
            FontSize = 18, MinHeight = 44, Margin = new Thickness(3, 4, 3, 7) };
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
        };
        AddText("حمایت کاملاً اختیاری است و قابلیتی را قفل یا باز نمی‌کند؛ پرداخت از داخل برنامه انجام نمی‌شود.", 13, true);
        shell.Content = panel;
        return shell;
    }

    internal static void Verify()
    {
        string? copied = null;
        var panel = Build(value => copied = value);
        if (panel.IsExpanded || copied != null) throw new InvalidOperationException("Support must be collapsed and passive by default.");
        var content = (StackPanel)panel.Content;
        var number = System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<TextBox>(content.Children));
        if (number.Text.Replace(" ", "") != CardNumber || !number.IsReadOnly || CardNumber.Length != 16 || number.FlowDirection != FlowDirection.LeftToRight)
            throw new InvalidOperationException("Support card formatting failed.");
        var button = System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<Button>(content.Children));
        if (AutomationProperties.GetName(button) != "کپی شماره کارت") throw new InvalidOperationException("Support copy accessibility failed.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (copied != CardNumber) throw new InvalidOperationException("Explicit copy failed.");
    }
}
