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
        public App() { H.UI.Glass.Install(PlayerPalette.Dark); }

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

        private async Task TestCodecs(string folder,string reportPath)
        {
            MainWindow? window=null;
            try
            {
                window=new MainWindow(false,true);
                MainWindow=window; window.ShowInTaskbar=false;window.Opacity=0;window.Show();
                var vm=(Services.MainViewModel)window.DataContext;
                vm.Volume=0;vm.RepeatMode=0;
                var files=Directory.GetFiles(folder).Where(MediaHandoff.IsMedia).OrderBy(x=>x).ToArray();
                if(files.Length<5)throw new InvalidOperationException("Insufficient fixtures");
                await vm.Import(files);
                if(vm.Playlist.Count!=files.Length || vm.IsPlaying)throw new InvalidOperationException("Explicit queue import");
                await vm.Import(files);
                if(vm.Playlist.Count!=files.Length)throw new InvalidOperationException("Duplicate queue");
                if(MediaHandoff.TryLocal(@"\\server\share\test.mp3",out _) || MediaHandoff.TryLocal("https://example.test/a.mp3",out _) || MediaHandoff.TryLocal("relative.mp3",out _))throw new InvalidOperationException("Disallowed paths");
                using(var report=new StreamWriter(reportPath))
                {
                    report.WriteLine("PASS input validation, explicit queue, no autoplay, deduplication");
                    foreach(var track in vm.Playlist)
                    {
                        vm.PlayTrackCommand.Execute(track);
                        bool played=false;
                        for(var i=0;i<60;i++)
                        {
                            if(vm.IsPlaying && vm.MediaPlayer.Time>200 && vm.MediaPlayer.Length>500){played=true;break;}
                            await Task.Delay(100);
                        }
                        if(!played)throw new InvalidOperationException("Decode failed: "+track.FileName+" "+vm.PlaybackStatus);
                        report.WriteLine("PASS "+track.FileName+" time="+vm.MediaPlayer.Time+" length="+vm.MediaPlayer.Length);report.Flush();
                        vm.StopCommand.Execute(null);await Task.Delay(250);
                    }
                    vm.EqualizerBands[0]=3;vm.ApplyEqualizer();
                    var studio=new Studio(vm){Owner=window,Icon=window.Icon};studio.Show();studio.UpdateLayout();studio.Close();
                    if(vm.EqualizerBands[0]!=3)throw new InvalidOperationException("Equalizer model lost");
                    report.WriteLine("PASS shared equalizer state; Studio opens");
                }
                await Task.Delay(500);window.Close();
            }
            catch(Exception e){File.AppendAllText(reportPath,e.ToString());window?.Close();Shutdown(1);}
        }

        private async Task TestFilms(string folder,string reportPath)
        {
            MainWindow? window=null;
            try
            {
                window=new MainWindow(false,true);
                MainWindow=window;window.ShowInTaskbar=false;
                window.WindowStartupLocation=WindowStartupLocation.Manual;window.Left=-10000;window.Top=-10000;
                window.Show();
                var vm=(Services.MainViewModel)window.DataContext;
                vm.Volume=0;vm.RepeatMode=0;
                var files=Directory.GetFiles(folder).Where(x=>MediaHandoff.VideoExtensions.Contains(Path.GetExtension(x),StringComparer.OrdinalIgnoreCase)).OrderBy(x=>x).ToArray();
                var sub=Path.Combine(folder,"persian.srt");
                if(files.Length==0||!Services.MainViewModel.TrySubtitle(sub,out _)||vm.AttachSubtitle(sub))throw new InvalidOperationException("Subtitle validation");
                var junction=Path.Combine(folder,"junction");
                if(Directory.Exists(junction) && (MediaHandoff.TryLocal(Path.Combine(junction,"h264.mp4"),out _) || Services.MainViewModel.TrySubtitle(Path.Combine(junction,"persian.srt"),out _)))throw new InvalidOperationException("Reparse ancestor accepted");
                await vm.Import(files);
                using(var report=new StreamWriter(reportPath))
                {
                    report.WriteLine("PASS valid UTF-8 SRT, no-video rejection, explicit import; reparse ancestor fixture="+Directory.Exists(junction));
                    foreach(var track in vm.Playlist)
                    {
                        vm.PlayTrackCommand.Execute(track);
                        bool played=false;
                        for(var i=0;i<80;i++)
                        {
                            if(vm.IsPlaying && vm.MediaPlayer.Time>200 && vm.MediaPlayer.VoutCount>0 && vm.MediaPlayer.VideoTrack>=0){played=true;break;}
                            await Task.Delay(100);
                        }
                        if(!played)throw new InvalidOperationException("Video decode failed: "+track.FileName+" "+vm.PlaybackStatus);
                        report.WriteLine("PASS "+track.FileName+" time="+vm.MediaPlayer.Time+" outputs="+vm.MediaPlayer.VoutCount+" track="+vm.MediaPlayer.VideoTrack);report.Flush();
                        if(track.FileName.StartsWith("h264",StringComparison.Ordinal))
                        {
                            if(!vm.AttachSubtitle(sub))throw new InvalidOperationException("Persian SRT attachment");
                            for(int i=0;i<40 && (vm.MediaPlayer.SpuCount<=1 || vm.MediaPlayer.Spu<0);i++)await Task.Delay(100);
                            if(vm.MediaPlayer.SpuCount<=1||vm.MediaPlayer.Spu<0)throw new InvalidOperationException("SRT track unavailable");
                            int id=vm.MediaPlayer.Spu;
                            vm.ToggleSubtitleCommand.Execute(null);
                            if(vm.MediaPlayer.Spu!=-1)throw new InvalidOperationException("SRT hide");
                            vm.ToggleSubtitleCommand.Execute(null);
                            if(vm.MediaPlayer.Spu!=id)throw new InvalidOperationException("SRT restore");
                            report.WriteLine("PASS Persian SRT attached, selected track="+id+", count="+vm.MediaPlayer.SpuCount+", hide/restore");
                            await Task.Delay(300);
                            report.WriteLine("Snapshot requested="+vm.MediaPlayer.TakeSnapshot(0,Path.Combine(folder,"subtitles-frame.png"),320,180));report.Flush();
                        }
                        vm.StopCommand.Execute(null);await Task.Delay(400);
                    }
                }
                await Task.Delay(500);window.Close();
            }
            catch(Exception e){File.AppendAllText(reportPath,e.ToString());window?.Close();Shutdown(1);}
        }

        private static void Capture(Window window, string folder, string name)
        {
            window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() => {}));
            window.UpdateLayout();
            var content = (FrameworkElement)window.Content;
            var client = content.RenderSize;
            var width = client.Width + content.Margin.Left + content.Margin.Right;
            var height = client.Height + content.Margin.Top + content.Margin.Bottom;
            const int dpi = 96;
            var bitmap = new RenderTargetBitmap((int)width, (int)height, dpi, dpi, PixelFormats.Pbgra32);
            // Draw in client coordinates, independent of the RTL window transform and outer margin.
            var drawing = new DrawingVisual();
            using (var dc = drawing.RenderOpen())
            {
                var bounds = new Rect(0, 0, width, height);
                if (window.FlowDirection == FlowDirection.RightToLeft)
                    dc.PushTransform(new ScaleTransform(-1, 1, width / 2, 0));
                dc.DrawRectangle(window.Background, null, bounds);
                dc.DrawRectangle(new VisualBrush(content) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds }, null, bounds);
                if (window.FlowDirection == FlowDirection.RightToLeft) dc.Pop();
            }
            bitmap.Render(drawing);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(folder, name + ".png"));
            encoder.Save(file);
            if (name == "layout-480")
            {
                foreach (int density in new[] { 120, 144, 192 })
                {
                    var large = new RenderTargetBitmap((int)Math.Ceiling(width*density/96d),
                        (int)Math.Ceiling(height*density/96d), density, density, PixelFormats.Pbgra32);
                    large.Render(drawing);
                    var png = new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(large));
                    using var scaled = File.Create(Path.Combine(folder, $"player-{density}.png"));
                    png.Save(scaled);
                }
            }
        }

        private H.Core.SingleInstance? instance;
        protected override void OnExit(ExitEventArgs e){instance?.Dispose();base.OnExit(e);}
        private async void OnStart(object sender, StartupEventArgs e)
        {
            PlayerPalette.Install(Resources);
            if(e.Args.Length==3 && e.Args[0]=="--test-films")
            {
                _=TestFilms(e.Args[1],e.Args[2]);return;
            }
            if(e.Args.Length==3 && e.Args[0]=="--test-codecs")
            {
                _=TestCodecs(e.Args[1],e.Args[2]);return;
            }
            if (e.Args.Length == 3 && e.Args[0] == "--test-playback")
            {
                _ = TestPlayback(e.Args[1], e.Args[2]);
                return;
            }
            if (e.Args.Length >= 2 && e.Args[0] == "--test-layout")
            {
                try
                {
                    Directory.CreateDirectory(e.Args[1]);
                    using var report = new StreamWriter(Path.Combine(e.Args[1],"layout-report.txt"));
                    var window = new MainWindow(true);
                    window.DataContext = new
                    {
                        UiFlowDirection = e.Args.Contains("--ltr") ? FlowDirection.LeftToRight : FlowDirection.RightToLeft, NowPlayingText = "آهنگ نمونه برای بررسی چیدمان",
                        ConnectionStatus = "مرکز متصل", CurrentLanguageDisplay = "فارسی", IsTrafficWatchConnected = true,
                        RepeatModeText = "تکرار خاموش", IsVideoTrack = false, CurrentTrack = new { Album = "آلبوم آزمایشی" }, Playlist = new [] { new { Title = "نمونه اول", Artist="هنرمند", Duration="03:10" }, new { Title = "نمونه دوم", Artist="هنرمند", Duration="02:17" } }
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
                    foreach (var size in new[] { new Size(420,480), new Size(480,480), new Size(520,480), new Size(640,500), new Size(760,540), new Size(780,540), new Size(1200,720) })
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
                        Capture(window, e.Args[1], $"layout-{size.Width}");
                        report.WriteLine($"PASS {size}: playlist {window.PlaylistList.ActualWidth:0}x{window.PlaylistList.ActualHeight:0}; footer {window.Footer.ActualHeight:0}");
                    }
                    if (window.Icon == null) throw new InvalidOperationException("Player icon missing");
                    double L(string key)
                    {
                        var color = ((SolidColorBrush)Resources[key]).Color;
                        double Channel(double x) => x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
                        return .2126 * Channel(color.R / 255d) + .7152 * Channel(color.G / 255d) + .0722 * Channel(color.B / 255d);
                    }
                    foreach (var (fg, bg) in new[] { ("UiText","UiPanel"), ("UiMuted","UiSelected"), ("UiInk","UiButton"), ("UiInk","UiHover"), ("UiPlayInk","UiPlay"), ("UiDanger","UiRemove") })
                    {
                        var ratio = (Math.Max(L(fg), L(bg)) + .05) / (Math.Min(L(fg), L(bg)) + .05);
                        report.WriteLine($"{fg}/{bg} {ratio:F2}");
                        if (ratio < 4.5) throw new InvalidOperationException("Low contrast " + fg);
                    }
                    // The real desktop may clamp a requested 1200 DIP window on a smaller monitor.
                    // Compare the measured pre-mini layout, not the nominal request.
                    var beforeMini = new Size(window.ActualWidth,window.ActualHeight);
                    var beforePlaylist = new Size(window.PlaylistList.ActualWidth,window.PlaylistList.ActualHeight);
                    window.MiniButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Capture(window, e.Args[1], "mini");
                    if (window.PlaylistCard.IsVisible || window.PlayPause.ActualHeight < 32) throw new InvalidOperationException("Mini transport");
                    window.Width = 780;
                    window.Height = 460;
                    Capture(window, e.Args[1], "mini-wide");
                    window.MiniButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();
                    window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() => {}));
                    window.UpdateLayout();
                    if (!window.PlaylistCard.IsVisible ||
                        Math.Abs(window.ActualWidth-beforeMini.Width)>2 || Math.Abs(window.ActualHeight-beforeMini.Height)>2 ||
                        Math.Abs(window.PlaylistList.ActualWidth-beforePlaylist.Width)>2 || Math.Abs(window.PlaylistList.ActualHeight-beforePlaylist.Height)>2)
                        throw new InvalidOperationException($"Restore {beforeMini} -> {window.ActualWidth}x{window.ActualHeight}; playlist {beforePlaylist} -> {window.PlaylistList.ActualWidth}x{window.PlaylistList.ActualHeight}");
                    report.WriteLine($"PASS mini/restore actual viewport and playlist {beforeMini}, {beforePlaylist}");
                    if(window.PlaylistEmptyHint.IsVisible)throw new InvalidOperationException("Empty hint shown with tracks");
                    window.DataContext=null;window.UpdateLayout();
                    window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                    if(!window.PlaylistEmptyHint.IsVisible)throw new InvalidOperationException("Empty playlist hint missing");
                    Capture(window, e.Args[1], "empty");
                    var studioOwner = new MainWindow(false, true);
                    var studio = new Studio((Services.MainViewModel)studioOwner.DataContext) { Owner = window, Icon = window.Icon, ShowInTaskbar = false, Opacity = 0 };
                    studio.Show();
                    foreach (var size in new[] { new Size(390,330), new Size(740,600) })
                    {
                        studio.Width = size.Width;
                        studio.Height = size.Height;
                        Capture(studio, e.Args[1], $"studio-{size.Width}");
                    }
                    studio.Close();
                    studioOwner.Close();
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
            string? request = null;
            if(e.Args.Length==2 && e.Args[0]=="--open-media")
            {
                if(!MediaHandoff.TryLocal(e.Args[1],out var local)){Shutdown(1);return;}
                request=local;
            }
            instance=H.Core.SingleInstance.TryEnter("player",out var registration);
            if(instance==null){
                if(registration==H.Core.SingleInstance.Registration.Unavailable){H.UI.WindowActivation.ReportUnavailable();Shutdown(1);return;}
                if(request!=null && !await MediaHandoff.SendAsync(request)){
                    MessageBox.Show("پخش‌کننده باز است. انتقال فایل کامل نشد؛ چند لحظه دیگر دوباره تلاش کنید.","پخش‌کننده H");
                    Shutdown(1);return;
                }
                Shutdown(0);return;
            }
            var player=new MainWindow();
            MainWindow=player;
            instance.Listen(()=>Dispatcher.BeginInvoke(new Action(()=>H.UI.WindowActivation.Show(player))));
            var handoffLife=new CancellationTokenSource();
            player.Closed+=(_,_)=>handoffLife.Cancel();
            _=MediaHandoff.ListenAsync(player.OfferMedia,handoffLife.Token);
            if(request!=null)player.Loaded+=(_,_)=>player.OfferMedia(request);
            MainWindow.Show();
        }
    }
}
