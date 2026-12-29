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

        // Isolated local fixture: no H Suite bus or companion publisher and no user media.
        private async Task TestPlayback(string audioPath, string reportPath)
        {
            MainWindow? window = null;
            try
            {
                window = new MainWindow(false, true);
                MainWindow = window;
                window.Title += " - QA";
                window.Show();
                var vm = (Services.MainViewModel)window.DataContext;
                vm.Volume = 0;
                var first = new Models.MediaTrack { FilePath=audioPath, Title="QA 1", Artist="Silent test", Duration="00:20" };
                var second = new Models.MediaTrack { FilePath=audioPath, Title="QA 2", Artist="Silent test", Duration="00:20" };
                vm.Playlist.Add(first); vm.Playlist.Add(second);
                var tb = window.TaskbarItemInfo;
                async Task Until(Func<bool> ready, string name)
                {
                    for(int i=0;i<80;i++) { if(ready()) return; await Task.Delay(100); }
                    throw new InvalidOperationException(name);
                }
                tb.ThumbButtonInfos[1].Command.Execute(null);
                await Until(()=>vm.IsPlaying && vm.Position>0 && tb.ProgressState==System.Windows.Shell.TaskbarItemProgressState.Normal,"Play and progress");
                tb.ThumbButtonInfos[1].Command.Execute(null);
                await Until(()=>!vm.IsPlaying && tb.ProgressState==System.Windows.Shell.TaskbarItemProgressState.Paused,"Pause");
                tb.ThumbButtonInfos[3].Command.Execute(null);
                await Until(()=>vm.IsPlaying && vm.CurrentTrack==second,"Next");
                tb.ThumbButtonInfos[0].Command.Execute(null);
                await Until(()=>vm.IsPlaying && vm.CurrentTrack==first,"Previous");
                tb.ThumbButtonInfos[2].Command.Execute(null);
                await Until(()=>!vm.IsPlaying && tb.ProgressState==System.Windows.Shell.TaskbarItemProgressState.None,"Stop");
                var studio = new Studio(vm){Owner=window,Icon=window.Icon};
                studio.Show(); studio.UpdateLayout();
                if(studio.Icon==null || studio.ActualWidth<390 || studio.ActualHeight<330) throw new InvalidOperationException("Studio icon or size");
                await Task.Delay(1200);
                studio.Close();
                File.WriteAllText(reportPath,"PASS actual LibVLC play/pause/next/previous/stop, taskbar command and progress states, Studio window/icon. Shell thumbnail click not simulated.");
                await Task.Delay(400);
                window.Close();
            }
            catch(Exception error)
            {
                File.WriteAllText(reportPath,error.ToString());
                window?.Close(); Shutdown(1);
            }
        }

        private void OnStart(object sender, StartupEventArgs e)
        {
            if (e.Args.Length == 3 && e.Args[0] == "--test-playback")
            {
                _ = TestPlayback(e.Args[1], e.Args[2]);
                return;
            }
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
                        IsVideoTrack = false, CurrentTrack = new { Album = "آلبوم آزمایشی" }, Playlist = new [] { new { Title = "نمونه اول", Artist="هنرمند", Duration="03:10" }, new { Title = "نمونه دوم", Artist="هنرمند", Duration="02:17" } }
                    };
                    var command = new CommunityToolkit.Mvvm.Input.RelayCommand(() => {});
                    var tb = PlayerChrome.CreateTaskbar(command, command, command, command);
                    PlayerChrome.Update(tb,false,false,false,0,null);
                    if(tb.ThumbButtonInfos.Count!=4 || tb.ThumbButtonInfos.Any(x=>x.IsEnabled || x.ImageSource==null)) throw new InvalidOperationException("Empty taskbar");
                    PlayerChrome.Update(tb,true,true,true,42,"Track");
                    if(tb.ProgressState!=System.Windows.Shell.TaskbarItemProgressState.Normal || tb.ProgressValue!=.42 || tb.ThumbButtonInfos.Any(x=>!x.IsEnabled)) throw new InvalidOperationException("Playing taskbar");
                    var pauseIcon=tb.ThumbButtonInfos[1].ImageSource;
                    PlayerChrome.Update(tb,true,true,false,42,"Track");
                    if(tb.ProgressState!=System.Windows.Shell.TaskbarItemProgressState.Paused || ReferenceEquals(pauseIcon,tb.ThumbButtonInfos[1].ImageSource)) throw new InvalidOperationException("Paused taskbar");
                    PlayerChrome.Update(tb,true,true,false,0,"Track");
                    if(tb.ProgressState!=System.Windows.Shell.TaskbarItemProgressState.None) throw new InvalidOperationException("Stopped taskbar");
                    report.WriteLine("PASS taskbar empty/play/pause/stop, icon states and progress");
                    window.ShowInTaskbar = false;
                    window.Opacity = 0;
                    window.WindowStartupLocation = WindowStartupLocation.Manual;
                    window.Left = -10000;
                    window.Top = -10000;
                    window.Show();
                    foreach (var size in new[] { new Size(480,480), new Size(520,480), new Size(640,500), new Size(780,540), new Size(1200,720) })
                    {
                        window.Width = size.Width;
                        window.Height = size.Height;
                        window.ApplyResponsiveLayout(size.Width);
                        window.UpdateLayout();
                        window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() => {}));
                        window.UpdateLayout();
                        var viewport = new Size(window.LayoutRoot.ActualWidth,window.LayoutRoot.ActualHeight);
                        report.WriteLine($"MEASURE {size}: root {viewport}; playlist {window.PlaylistList.ActualWidth:0}x{window.PlaylistList.ActualHeight:0}; footer {window.Footer.ActualWidth:0}x{window.Footer.ActualHeight:0}; play {window.PlayPause.ActualWidth:0}x{window.PlayPause.ActualHeight:0}");
                        report.Flush();
                        if(window.PlaylistList.ActualHeight<50 || window.PlaylistList.ActualWidth<100 ||
                           window.PlayPause.ActualWidth<32 || window.PlayPause.ActualHeight<32 || window.Footer.ActualHeight<30)
                            throw new InvalidOperationException($"Insufficient player or playlist area at {size}");
                        var target = new RenderTargetBitmap((int)viewport.Width, (int)viewport.Height,96,96,PixelFormats.Pbgra32);
                        target.Render(window.LayoutRoot);
                        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(target));
                        using(var f=File.Create(Path.Combine(e.Args[1],$"layout-{size.Width}.png"))) png.Save(f);
                        report.WriteLine($"PASS {size}: playlist {window.PlaylistList.ActualWidth:0}x{window.PlaylistList.ActualHeight:0}; footer {window.Footer.ActualHeight:0}");
                    }
                    window.Close();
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
