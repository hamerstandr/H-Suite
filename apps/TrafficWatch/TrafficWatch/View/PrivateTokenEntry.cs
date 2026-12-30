using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace TrafficWatch
{
    // Keeps the visible TextBox empty whenever the token is masked.
    // Text is compatible with the original settings load/save/generate routines.
    public sealed class PrivateTokenEntry : Grid
    {
        private readonly PasswordBox masked = new PasswordBox();
        private readonly TextBox plain = new TextBox { Visibility = Visibility.Collapsed };
        private readonly Button toggle = new Button { Content = "نمایش", Margin = new Thickness(5,0,0,0), Padding = new Thickness(8,3,8,3) };
        private bool revealed;

        public PrivateTokenEntry()
        {
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            masked.FlowDirection = plain.FlowDirection = FlowDirection.LeftToRight;
            AutomationProperties.SetName(masked, "توکن امنیتی (پنهان)");
            AutomationProperties.SetName(plain, "توکن امنیتی (آشکار)");
            AutomationProperties.SetName(toggle, "نمایش یا پنهان‌کردن توکن امنیتی");
            SetColumn(toggle, 1);
            Children.Add(masked);
            Children.Add(plain);
            Children.Add(toggle);
            toggle.Click += (_, _) => SetRevealed(!revealed);
            Unloaded += (_, _) => SetRevealed(false);
        }

        public string Text
        {
            get => revealed ? plain.Text : masked.Password;
            set
            {
                if (revealed) plain.Text = value ?? "";
                else { masked.Password = value ?? ""; plain.Clear(); }
            }
        }

        private void SetRevealed(bool show)
        {
            if (show == revealed) return;
            if (show)
            {
                plain.Text = masked.Password;
                masked.Visibility = Visibility.Collapsed;
                plain.Visibility = Visibility.Visible;
                toggle.Content = "پنهان";
            }
            else
            {
                masked.Password = plain.Text;
                plain.Clear();
                plain.Visibility = Visibility.Collapsed;
                masked.Visibility = Visibility.Visible;
                toggle.Content = "نمایش";
            }
            revealed = show;
        }
    }
}