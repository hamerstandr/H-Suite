using System.Windows;

namespace TrafficWatch.View
{
    public partial class WelcomeWindow : Window
    {
        public WelcomeWindow() { InitializeComponent(); }
        internal void Fail(bool timedOut)
        {
            Title = timedOut ? "TrafficWatch | Startup timed out" : "TrafficWatch | Startup failed";
            StartupProgress.Visibility = Visibility.Collapsed;
            StatusText.Text = timedOut
                ? "آماده‌سازی پس از ۱۵ ثانیه تکمیل نشد. برای جلوگیری از نمایش آمار نادرست، پایش شروع نشد. از برنامه خارج شوید و دوباره اجرا کنید؛ در صورت تکرار، وضعیت Npcap و کارت شبکه را بررسی کنید."
                : "راه‌اندازی پایش شبکه انجام نشد. از برنامه خارج شوید و دوباره اجرا کنید؛ در صورت تکرار، وضعیت Npcap و کارت شبکه را بررسی کنید.";
        }
        private void Exit_Click(object sender, RoutedEventArgs e) => Close();
    }
}