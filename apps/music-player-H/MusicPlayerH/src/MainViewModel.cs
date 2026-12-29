using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using Newtonsoft.Json;
using MediaTrack = MusicPlayerH.Models.MediaTrack;


namespace MusicPlayerH.Services
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly LibVLC _libVLC;
        private readonly MediaPlayer _mediaPlayer;
        private readonly DispatcherTimer _positionTimer = new(DispatcherPriority.Background);
        private readonly CompanionStatus.Publisher? _publisher;
        private bool _syncing, _disposed;
        private Action? _detachMediaEvents;
        [ObservableProperty]
        private bool _isTrafficWatchConnected;
        private readonly LanguageService _languageService;

        [ObservableProperty]
        private ObservableCollection<MediaTrack> _playlist = new();

        [ObservableProperty]
        private MediaTrack? _currentTrack;

        [ObservableProperty]
        private bool _isPlaying;
        private bool _allowAutoAdvance;
        private int lastSpu=-1;
        [RelayCommand]
        private void LoadSubtitle()
        {
            if(CurrentTrack==null || !IsVideoTrack){PlaybackStatus=GetLocalizedString("SubtitleNoVideo");return;}
            var dialog=new Microsoft.Win32.OpenFileDialog{Title=GetLocalizedString("LoadSubtitle"),Filter="SubRip UTF-8 (*.srt)|*.srt",Multiselect=false,CheckFileExists=true};
            if(dialog.ShowDialog()==true && !AttachSubtitle(dialog.FileName))
                PlaybackStatus=GetLocalizedString("SubtitleError");
        }
        internal static bool TrySubtitle(string file,out string local)
        {
            local="";
            try
            {
                if(string.IsNullOrWhiteSpace(file)|| !Path.IsPathFullyQualified(file)||file.Length<4||!char.IsAsciiLetter(file[0])||file[1]!=':'||file[2]!='\\'||file.AsSpan(2).Contains(':'))return false;
                string full=Path.GetFullPath(file);
                if(!Path.GetExtension(full).Equals(".srt",StringComparison.OrdinalIgnoreCase)||!MediaHandoff.IsDirectLocal(full))return false;
                var info=new FileInfo(full);
                if(info.Length is <1 or >2097152)return false;
                using var stream=File.OpenRead(full);
                var bytes=new byte[(int)info.Length];stream.ReadExactly(bytes);
                string text=new System.Text.UTF8Encoding(false,true).GetString(bytes);
                if(!text.Contains("-->")||text.Contains('\0'))return false;
                local=full;return true;
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){return false;}
        }
        internal bool AttachSubtitle(string file)
        {
            if(CurrentTrack==null||!IsVideoTrack||!TrySubtitle(file,out var local))return false;
            if(!_mediaPlayer.IsPlaying && _mediaPlayer.State!=VLCState.Paused)
            {
                CurrentTrack.SubtitlePath=local;
                PlaybackStatus=GetLocalizedString("SubtitleReady");
                return true;
            }
            if(!_mediaPlayer.AddSlave(MediaSlaveType.Subtitle,new Uri(local).AbsoluteUri,true))return false;
            CurrentTrack.SubtitlePath=local;
            PlaybackStatus=GetLocalizedString("SubtitleReady");
            return true;
        }
        [RelayCommand]
        private void ToggleSubtitle()
        {
            if(CurrentTrack==null||!IsVideoTrack||_mediaPlayer.SpuCount<=1){PlaybackStatus=GetLocalizedString("SubtitleNoTrack");return;}
            if(_mediaPlayer.Spu>=0)
            {
                lastSpu=_mediaPlayer.Spu;
                if(!_mediaPlayer.SetSpu(-1))PlaybackStatus=GetLocalizedString("SubtitleError");
            }
            else
            {
                var tracks=_mediaPlayer.SpuDescription.Where(x=>x.Id>=0).ToArray();
                if(tracks.Length==0){PlaybackStatus=GetLocalizedString("SubtitleNoTrack");return;}
                int id=tracks.Any(x=>x.Id==lastSpu)?lastSpu:tracks[0].Id;
                if(!_mediaPlayer.SetSpu(id))PlaybackStatus=GetLocalizedString("SubtitleError");
            }
        }
        [ObservableProperty] private int _repeatMode = 1;
        [ObservableProperty] private string _playbackStatus = "";
        public string RepeatModeText => GetLocalizedString(RepeatMode switch {0=>"RepeatOff",1=>"RepeatList",_=>"RepeatOne"});
        partial void OnRepeatModeChanged(int value) => OnPropertyChanged(nameof(RepeatModeText));
        [RelayCommand] private void CycleRepeat() => RepeatMode=(RepeatMode+1)%3;
        private void AdvanceAtEnd()
        {
            if(CurrentTrack==null || Playlist.Count==0)return;
            if(RepeatMode==2){PlayTrack(CurrentTrack);return;}
            if(RepeatMode==0 && Playlist.IndexOf(CurrentTrack)==Playlist.Count-1){Stop();return;}
            PlayNext();
        }
        private Equalizer? _equalizer;
        internal float[] EqualizerBands { get; } = new float[10];
        internal void ApplyEqualizer()
        {
            var eq = _equalizer ??= new Equalizer();
            for(uint i=0;i<EqualizerBands.Length;i++)eq.SetAmp(EqualizerBands[i],i);
            _mediaPlayer.SetEqualizer(eq);
        }

        [ObservableProperty]
        private double _position;

        [ObservableProperty]
        private double _duration;

        [ObservableProperty]
        private string _currentTime = "0:00";

        [ObservableProperty]
        private string _totalTime = "0:00";

        [ObservableProperty]
        private string _connectionStatus = "مرکز خاموش است";

        [ObservableProperty]
        private bool _isMuted;

        [ObservableProperty]
        private double _volume = 50;

        [ObservableProperty]
        private string _nowPlayingText = "هیچ آهنگی انتخاب نشده است";

        [ObservableProperty]
        private bool _isLanguageMenuOpen;

        [ObservableProperty]
        private string _currentLanguageDisplay = "فارسی";

        [ObservableProperty]
        private FlowDirection _uiFlowDirection = FlowDirection.RightToLeft;

        [ObservableProperty]
        private bool _isVideoTrack;

        partial void OnCurrentTrackChanged(MediaTrack? value)
        {
            var ext = Path.GetExtension(value?.FilePath ?? "").ToLowerInvariant();
            IsVideoTrack = MediaHandoff.VideoExtensions.Contains(ext);
        }

        // Expose MediaPlayer for VideoView
        public MediaPlayer MediaPlayer => _mediaPlayer;

        public MainViewModel(bool isolated = false)
        {
            // Initialize Language Service
            _languageService = LanguageService.Instance;
            _languageService.Initialize();
            _currentLanguageDisplay = _languageService.CurrentLanguageName;

            // Initialize LibVLC for audio and video support
            Core.Initialize();
            _libVLC = new LibVLC(enableDebugLogs: false);
            _mediaPlayer = new MediaPlayer(_libVLC);

            var ui = Dispatcher.CurrentDispatcher;
            void Post(Action action) => ui.InvokeAsync(() => { if (!_disposed) action(); });
            EventHandler<EventArgs> playing = (_, _) => Post(() => { if (_allowAutoAdvance) IsPlaying = true; });
            EventHandler<EventArgs> paused = (_, _) => Post(() => IsPlaying = false);
            EventHandler<EventArgs> stopped = (_, _) => Post(() => IsPlaying = false);
            EventHandler<EventArgs> ended = (_, _) => Post(() => { if (_allowAutoAdvance && CurrentTrack != null) AdvanceAtEnd(); });
            EventHandler<MediaPlayerLengthChangedEventArgs> length = (_, e) =>
            {
                double seconds = e.Length / 1000.0;
                Post(() => { if (CurrentTrack != null) { Duration = seconds; TotalTime = FormatTime(seconds); } });
            };
            EventHandler<EventArgs> failed = (_, _) => Post(() => { _allowAutoAdvance=false; IsPlaying=false; PlaybackStatus=GetLocalizedString("CannotPlay"); });
            _mediaPlayer.EncounteredError += failed;
            _mediaPlayer.Playing += playing;
            _mediaPlayer.Paused += paused;
            _mediaPlayer.Stopped += stopped;
            _mediaPlayer.EndReached += ended;
            _mediaPlayer.LengthChanged += length;
            _detachMediaEvents = () =>
            {
                _mediaPlayer.EncounteredError -= failed;
                _mediaPlayer.Playing -= playing;
                _mediaPlayer.Paused -= paused;
                _mediaPlayer.Stopped -= stopped;
                _mediaPlayer.EndReached -= ended;
                _mediaPlayer.LengthChanged -= length;
            };
            _mediaPlayer.Volume = (int)Volume;
            _positionTimer.Interval = TimeSpan.FromMilliseconds(400);
            _positionTimer.Tick += (_, _) =>
            {
                if (!IsPlaying || _disposed) return;
                _syncing = true;
                try
                {
                    Position = Math.Clamp(_mediaPlayer.Position * 100, 0, 100);
                    CurrentTime = FormatTime(_mediaPlayer.Time / 1000.0);
                }
                finally { _syncing = false; }
            };
            _positionTimer.Start();
            UpdateUiTexts();
            if (!isolated) _publisher = new CompanionStatus.Publisher("music-player", () => (int)Position,
                connected => { IsTrafficWatchConnected = connected; UpdateUiTexts(); });
        }

        [RelayCommand]
        private void ToggleMute()
        {
            IsMuted = !IsMuted;
            _mediaPlayer.Mute = IsMuted;
        }

        private string FormatTime(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) return "0:00";
            
            var minutes = (int)(seconds / 60);
            var secs = (int)(seconds % 60);
            return $"{minutes}:{secs:D2}";
        }

        [RelayCommand]
        private async Task AddFiles()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = GetLocalizedString("SelectFilesTitle"), Filter = GetLocalizedString("MediaFilter") + "|" + MediaHandoff.Filter + "|" + GetLocalizedString("AllFilesFilter") + "|*.*",
                Multiselect = true
            };
            if (dialog.ShowDialog() == true) await Import(dialog.FileNames);
        }

        [RelayCommand]
        private async Task AddFolder()
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = GetLocalizedString("SelectFolderTitle") };
            if (dialog.ShowDialog() != true) return;
            var folder = dialog.FolderName;
            try
            {
                var files = await Task.Run(() => Directory.EnumerateFiles(folder)
                    .Where(IsMediaFile).OrderBy(f => f).ToArray());
                await Import(files);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!_disposed) MessageBox.Show(GetLocalizedString("FolderAccessError"), GetLocalizedString("WindowTitle"));
            }
        }

        internal async Task Import(string[] files, bool autoplay=true)
        {
            if (_disposed) return;
            var known = new System.Collections.Generic.HashSet<string>(
                Playlist.Select(t => t.FilePath), StringComparer.OrdinalIgnoreCase);
            int added = 0;
            foreach (var file in files)
            {
                if (_disposed) return;
                if (!MediaHandoff.TryLocal(file,out var local) || !known.Add(local)) continue;
                Playlist.Add(new MediaTrack
                {
                    FilePath = local, FileName = Path.GetFileName(local),
                    Title = Path.GetFileNameWithoutExtension(local),
                    Artist = "—", Album = GetLocalizedString("UnknownAlbum"), Duration = "—"
                });
                if (++added % 64 == 0) await Dispatcher.Yield(DispatcherPriority.Background);
            }
            if (autoplay && !_disposed && CurrentTrack == null && Playlist.Count > 0) PlayTrack(Playlist[0]);
        }

        private bool IsMediaFile(string path) => MediaHandoff.IsMedia(path);

        [RelayCommand]
        private void PlayTrack(MediaTrack? track)
        {
            if (track == null) return;

            _allowAutoAdvance = true;
            CurrentTrack = track;
            NowPlayingText = $"{track.Title} - {track.Artist}";

            PlaybackStatus="";
            if(!MediaHandoff.TryLocal(track.FilePath,out var validated)){Stop();PlaybackStatus=GetLocalizedString("CannotPlay");return;}
            lastSpu=-1;
            using var media = new Media(_libVLC, validated, FromType.FromPath);
            media.AddOption(":subsdec-encoding=UTF-8");
            if(track.SubtitlePath!=null && TrySubtitle(track.SubtitlePath,out var sub))
                media.AddSlave(MediaSlaveType.Subtitle,4,new Uri(sub).AbsoluteUri);
            if(!_mediaPlayer.Play(media)){_allowAutoAdvance=false;IsPlaying=false;PlaybackStatus=GetLocalizedString("CannotPlay");}
        }

        [RelayCommand]
        private void PlayPause()
        {
            if (_mediaPlayer.IsPlaying)
                _mediaPlayer.Pause();
            else if (CurrentTrack != null)
            {
                _allowAutoAdvance = true;
                _mediaPlayer.Play();
            }
            else if (Playlist.Count > 0)
                PlayTrack(Playlist[0]);
        }

        [RelayCommand]
        private void Stop()
        {
            _allowAutoAdvance = false;
            _mediaPlayer.Stop();
            IsPlaying = false;
            Position = 0;
            CurrentTime = "0:00";
        }

        [RelayCommand]
        private void PlayNext()
        {
            if (CurrentTrack == null || Playlist.Count == 0) return;

            var currentIndex = Playlist.IndexOf(CurrentTrack);
            var nextIndex = (currentIndex + 1) % Playlist.Count;
            PlayTrack(Playlist[nextIndex]);
        }

        [RelayCommand]
        private void PlayPrevious()
        {
            if (CurrentTrack == null || Playlist.Count == 0) return;

            var currentIndex = Playlist.IndexOf(CurrentTrack);
            var prevIndex = currentIndex > 0 ? currentIndex - 1 : Playlist.Count - 1;
            PlayTrack(Playlist[prevIndex]);
        }

        [RelayCommand]
        private void RemoveSelectedTrack(MediaTrack? track)
        {
            if (track == null) return;

            var wasPlaying = CurrentTrack == track;
            Playlist.Remove(track);

            if (wasPlaying)
            {
                Stop();
                CurrentTrack = null;
                Duration = 0; TotalTime = "0:00";
                NowPlayingText = GetLocalizedString("NoTrackSelected");
            }
        }

        [RelayCommand]
        private void ClearPlaylist()
        {
            Stop();
            Playlist.Clear();
            CurrentTrack = null;
            Duration = 0; TotalTime = "0:00";
            NowPlayingText = GetLocalizedString("NoTrackSelected");
        }

        partial void OnVolumeChanged(double value)
        {
            _mediaPlayer.Volume = (int)value;
        }

        partial void OnPositionChanged(double value)
        {
            if (_syncing || _disposed || CurrentTrack==null || !_mediaPlayer.IsSeekable) return;
            _mediaPlayer.Position = (float)(value / 100.0);
        }

        partial void OnCurrentLanguageDisplayChanged(string value)
        {
            OnPropertyChanged(nameof(RepeatModeText));
            UpdateUiTexts();
        }

        private void UpdateUiTexts()
        {
            // Update connection status based on current language
            ConnectionStatus = !CompanionStatus.Publisher.Enabled ? GetLocalizedString("HubOffStatus") : IsTrafficWatchConnected
                ? GetLocalizedString("ConnectedStatus") 
                : GetLocalizedString("DisconnectedStatus");
            
            UiFlowDirection = _languageService.CurrentLanguage == SupportedLanguage.EN ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            NowPlayingText = CurrentTrack != null 
                ? $"{CurrentTrack.Title} - {CurrentTrack.Artist}" 
                : GetLocalizedString("NoTrackSelected");
        }

        private string GetLocalizedString(string key)
        {
            try
            {
                if (Application.Current.Resources[key] is string value)
                {
                    return value;
                }
            }
            catch { }
            return key;
        }

        [RelayCommand]
        private void SetLanguageFA()
        {
            _languageService.LoadLanguage(SupportedLanguage.FA);
            CurrentLanguageDisplay = _languageService.CurrentLanguageName;
            IsLanguageMenuOpen = false;
        }

        [RelayCommand]
        private void SetLanguageAR()
        {
            _languageService.LoadLanguage(SupportedLanguage.AR);
            CurrentLanguageDisplay = _languageService.CurrentLanguageName;
            IsLanguageMenuOpen = false;
        }

        [RelayCommand]
        private void SetLanguageEN()
        {
            _languageService.LoadLanguage(SupportedLanguage.EN);
            CurrentLanguageDisplay = _languageService.CurrentLanguageName;
            IsLanguageMenuOpen = false;
        }

        [RelayCommand]
        private void ToggleLanguageMenu()
        {
            IsLanguageMenuOpen = !IsLanguageMenuOpen;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _publisher?.Dispose();
            _positionTimer.Stop();
            _allowAutoAdvance = false;
            _detachMediaEvents?.Invoke();
            _detachMediaEvents = null;
            _mediaPlayer.Stop();
            _mediaPlayer.Dispose();
            _equalizer?.Dispose();
            _libVLC.Dispose();
        }
    }
}
