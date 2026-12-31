using System.IO;
using System.Linq;
using H.Core;
using System.Windows;
using LibVLCSharp.WPF;
using MusicPlayerH.Services;

namespace MusicPlayerH
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel = null!;
        private VideoView? _videoView;

        public MainWindow() : this(false) { }
        private bool offering;
        internal async void OfferMedia(string path)
        {
            if(offering || !MediaHandoff.TryLocal(path,out var local)) return;
            offering=true;
            try
            {
                if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
                Activate();
                if(MessageBox.Show(this, "فایل زیر به صف پخش افزوده شود؟\n"+local,"افزودن فایل محلی",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)
                    await _viewModel.Import(new[]{local});
            }
            finally{offering=false;}
        }

        // Layout-only instance avoids LibVLC, media playback, Bus listeners and user state.
        internal MainWindow(bool layoutOnly, bool isolated = false)
        {
            InitializeComponent();
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == System.Windows.Input.Key.M && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
                {
                    if (!e.IsRepeat) ToggleMini(this, e);
                    e.Handled = true;
                }
            };
            ApplyResponsiveLayout(Width);
            SizeChanged += (_, e) => ApplyResponsiveLayout(e.NewSize.Width);
            if (layoutOnly) return;

            _viewModel = new MainViewModel(isolated);
            DataContext = _viewModel;
            var taskbar = PlayerChrome.CreateTaskbar(_viewModel.PlayPreviousCommand, _viewModel.PlayPauseCommand, _viewModel.StopCommand, _viewModel.PlayNextCommand);
            TaskbarItemInfo = taskbar;
            void RefreshTaskbar() => PlayerChrome.Update(taskbar, _viewModel.Playlist.Count > 0, _viewModel.CurrentTrack != null, _viewModel.IsPlaying, _viewModel.Position, _viewModel.NowPlayingText);
            System.ComponentModel.PropertyChangedEventHandler change = (_, _) => RefreshTaskbar();
            System.Collections.Specialized.NotifyCollectionChangedEventHandler playlistChange = (_, _) => RefreshTaskbar();
            _viewModel.PropertyChanged += change;
            _viewModel.Playlist.CollectionChanged += playlistChange;
            Closed += (_, _) => { _viewModel.PropertyChanged -= change; _viewModel.Playlist.CollectionChanged -= playlistChange; };
            RefreshTaskbar();
            H.UI.Glass.Attach(this,PlayerPalette.Dark);
            var life=new System.Threading.CancellationTokenSource();
            Closed+=(_,_)=>life.Cancel();
            if(!isolated){
                _ = Meter(life.Token);
                var playlistPipe=ManagedDownloadPipe.PublishPlaylist(async cancellation=>{
                    var paths=await Dispatcher.InvokeAsync(() => _viewModel.Playlist
                        .Select(track=>track.FilePath).Take(512).ToArray(),
                        System.Windows.Threading.DispatcherPriority.Background,cancellation);
                    var items=new System.Collections.Generic.List<ManagedDownloadEntry>();
                    foreach(string path in paths){
                        cancellation.ThrowIfCancellationRequested();
                        if(!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\",System.StringComparison.Ordinal) ||
                            Path.GetExtension(path).ToLowerInvariant() is not
                                (".mp3" or ".wav" or ".flac" or ".ogg" or ".oga" or ".m4a" or ".m4b" or ".aac"))continue;
                        try{
                            var file=new FileInfo(path);
                            if(!file.Exists || (file.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                            items.Add(new ManagedDownloadEntry(file.Name,file.Length,file.FullName,file.LastWriteTimeUtc.Ticks));
                        }catch(System.Exception e) when(e is IOException or System.UnauthorizedAccessException or System.ArgumentException){}
                    }
                    return items.ToArray();
                });
                Closed+=(_,_)=>playlistPipe.Dispose();
            }
            if (!isolated) _=H.Core.Bus.Listen(true,code=>{
                if(_viewModel.Playlist.Count==0) return false;
                switch(code){
                    case H.Core.ActionCode.Toggle: _viewModel.PlayPauseCommand.Execute(null); break;
                    case H.Core.ActionCode.Stop: _viewModel.StopCommand.Execute(null); break;
                    case H.Core.ActionCode.Next: _viewModel.PlayNextCommand.Execute(null); break;
                    case H.Core.ActionCode.Previous: _viewModel.PlayPreviousCommand.Execute(null); break;
                    default: return false;
                }
                return true;
            },life.Token);

            // Initialize VideoView for video playback
            InitializeVideoView();

            Closing += (_, _) =>
            {
                life.Cancel();
                _viewModel.StopCommand.Execute(null);
                if (_videoView != null)
                {
                    _videoView.MediaPlayer = null;
                    VideoView.Content = null;
                    (_videoView as IDisposable)?.Dispose();
                    _videoView = null;
                }
            };
            Closed += (_, _) => { _viewModel.Dispose(); life.Dispose(); };
        }

        private Size? fullSize;
        private WindowState previousState;

        internal void ToggleMini(object sender, RoutedEventArgs e)
        {
            if (fullSize is Size original)
            {
                fullSize = null;
                MinHeight = 480;
                Width = original.Width;
                Height = original.Height;
                PlaylistCard.Visibility = Visibility.Visible;
                WindowState = previousState;
            }
            else
            {
                previousState = WindowState;
                WindowState = WindowState.Normal;
                fullSize = new Size(Width, Height);
                PlaylistCard.Visibility = Visibility.Collapsed;
                MinHeight = 340;
                Width = MinWidth;
                Height = MinHeight;
            }
            ApplyResponsiveLayout(Width);
        }

        internal void ApplyResponsiveLayout(double width)
        {
            var narrow = fullSize.HasValue || width < 690;
            var compact = width < 560;
            // Preserve the connection indicator and tooltip without displacing the title or action buttons.
            ConnectionCaption.MaxWidth = width < 470 ? 64 : 110;
            // Keep action labels readable at minimum width; WrapPanel handles wrapping.
            StudioCaption.Visibility = AddFilesCaption.Visibility = AddFolderCaption.Visibility = ClearCaption.Visibility = Visibility.Visible;
            NowPlayingCard.Padding = compact ? new Thickness(7) : new Thickness(12);
            PlaylistCard.Padding = compact ? new Thickness(7) : new Thickness(12);
            NowColumn.Width = new GridLength(narrow ? 1 : 2, GridUnitType.Star);
            ListColumn.Width = narrow ? new GridLength(0) : new GridLength(3, GridUnitType.Star);
            NowRow.Height = fullSize.HasValue ? new GridLength(1, GridUnitType.Star) : narrow ? new GridLength(compact ? 90 : 112) : new GridLength(1, GridUnitType.Star);
            ListRow.Height = narrow && !fullSize.HasValue ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            System.Windows.Controls.Grid.SetRow(PlaylistCard, narrow ? 1 : 0);
            System.Windows.Controls.Grid.SetColumn(PlaylistCard, narrow ? 0 : 1);
            NowPlayingCard.Margin = narrow ? new Thickness(0,0,0,6) : new Thickness(0,0,7,0);
            CoverRow.Height = new GridLength(1, GridUnitType.Star);
            TrackRow.Height = narrow ? new GridLength(0) : GridLength.Auto;
            CoverColumn.Width = narrow ? new GridLength(compact ? 90 : 138) : new GridLength(1, GridUnitType.Star);
            TrackColumn.Width = narrow ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            System.Windows.Controls.Grid.SetRow(TrackInfo, narrow ? 0 : 1);
            System.Windows.Controls.Grid.SetColumn(TrackInfo, narrow ? 1 : 0);
            Cover.Margin = narrow ? new Thickness(0,0,9,0) : new Thickness(0,0,0,8);
        }

        private async System.Threading.Tasks.Task Meter(System.Threading.CancellationToken token)
        {
            NAudio.Wave.AudioFileReader? reader=null;
            string? last=null;
            var samples=new float[4096];
            try {
                while(!token.IsCancellationRequested)
                {
                    await System.Threading.Tasks.Task.Delay(110,token);
                    var path=_viewModel.CurrentTrack?.FilePath;
                    var time=_viewModel.MediaPlayer.Time;
                    if(!_viewModel.IsPlaying || path==null || time<0 || !new[]{".wav",".mp3"}.Contains(System.IO.Path.GetExtension(path),StringComparer.OrdinalIgnoreCase)){
                        Signal.Value=0;
                        if(reader!=null){reader.Dispose();reader=null;last=null;}
                        continue;
                    }
                    var peak=await System.Threading.Tasks.Task.Run(()=>{
                        try{
                            if(last!=path){
                                last=path;reader?.Dispose();reader=null;
                                reader=new NAudio.Wave.AudioFileReader(path);
                            }
                            if(reader==null)return 0f;
                            reader.CurrentTime=System.TimeSpan.FromMilliseconds(time);
                            int count=reader.Read(samples,0,samples.Length);
                            float max=0;
                            for(int i=0;i<count;i++)max=System.Math.Max(max,System.Math.Abs(samples[i]));
                            return max;
                        }catch{reader?.Dispose();reader=null;return 0f;}
                    },token);
                    Signal.Value=System.Math.Max(peak,Signal.Value*.67);
                }
            }catch(System.OperationCanceledException){}
            finally{reader?.Dispose();}
        }

        private Studio? studio;
        private void OpenStudio(object sender,RoutedEventArgs args)
        {
            if(studio!=null){ studio.Activate(); return; }
            studio=new Studio(_viewModel){Owner=this, Icon=Icon};
            studio.Closed+=(_,_)=>studio=null;
            studio.Show();
        }
        private void PlaylistKeyDown(object sender,System.Windows.Input.KeyEventArgs e)
        {
            if(_viewModel!=null&&e.Key==System.Windows.Input.Key.Enter&&e.OriginalSource is not System.Windows.Controls.Button&&PlaylistList.SelectedItem is MusicPlayerH.Models.MediaTrack track&&
                _viewModel.PlayTrackCommand.CanExecute(track))
            {
                _viewModel.PlayTrackCommand.Execute(track);
                e.Handled=true;
            }
        }

        private void PlaySelected(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.ListBox { SelectedItem: MusicPlayerH.Models.MediaTrack track })
                _viewModel.PlayTrackCommand.Execute(track);
        }

        private void InitializeVideoView()
        {
            _videoView = new VideoView
            {
                MediaPlayer = _viewModel.MediaPlayer
            };
            
            VideoView.Content = _videoView;
        }
    }
}
