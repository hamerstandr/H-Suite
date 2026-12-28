using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MusicPlayerH
{
    public partial class App : Application
    {
        public App() { H.UI.Glass.Install(true); }

        private void OnStart(object sender, StartupEventArgs e)
        {
            if (e.Args.Length == 2 && e.Args[0] == "--test-layout")
            {
                try
                {
                    Directory.CreateDirectory(e.Args[1]);
                    using var report = new StreamWriter(Path.Combine(e.Args[1],"layout-report.txt"));
                    var window = new MainWindow(true);
                    window.DataContext = new
                    {
                        UiFlowDirection = FlowDirection.RightToLeft, NowPlayingText = "آهنگ نمونه برای بررسی چیدمان",
                        ConnectionStatus = "مرکز متصل", CurrentLanguageDisplay = "فارسی", IsTrafficWatchConnected = true,
                        IsVideoTrack = false, CurrentTrack = new { Album = "آلبوم آزمایشی" }
                    };
                    foreach (var size in new[] { new Size(480,450), new Size(640,500), new Size(780,540), new Size(1200,720) })
                    {
                        window.ApplyResponsiveLayout(size.Width);
                        var viewport = new Size(size.Width-28,size.Height-46);
                        window.LayoutRoot.Measure(viewport);
                        window.LayoutRoot.Arrange(new Rect(viewport));
                        window.LayoutRoot.UpdateLayout();
                        if(window.PlaylistList.ActualHeight<25 || window.PlaylistList.ActualWidth<100 ||
                           window.PlayPause.ActualWidth<20 || window.Footer.ActualHeight<30)
                            throw new InvalidOperationException($"Insufficient player or playlist area at {size}");
                        var target = new RenderTargetBitmap((int)viewport.Width, (int)viewport.Height,96,96,PixelFormats.Pbgra32);
                        target.Render(window.LayoutRoot);
                        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(target));
                        using(var f=File.Create(Path.Combine(e.Args[1],$"layout-{size.Width}.png"))) png.Save(f);
                        report.WriteLine($"PASS {size}: playlist {window.PlaylistList.ActualWidth:0}x{window.PlaylistList.ActualHeight:0}; footer {window.Footer.ActualHeight:0}");
                    }
                    Shutdown(0);
                }
                catch(Exception error)
                {
                    File.WriteAllText(Path.Combine(e.Args[1],"layout-error.txt"),error.ToString());
                    Shutdown(1);
                }
                return;
            }
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
    }
}
