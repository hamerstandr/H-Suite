using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;

namespace MusicPlayerH;

// Native WPF taskbar controls share the existing playback commands.
internal static class PlayerChrome
{
    private static readonly ImageSource Previous = Glyph("M2,3 H5 V21 H2 Z M8,12 L21,3 V21 Z");
    private static readonly ImageSource Play = Glyph("M4,2 L21,12 L4,22 Z");
    private static readonly ImageSource Pause = Glyph("M4,2 H10 V22 H4 Z M14,2 H20 V22 H14 Z");
    private static readonly ImageSource Stop = Glyph("M4,4 H20 V20 H4 Z");
    private static readonly ImageSource Next = Glyph("M2,3 L15,12 L2,21 Z M18,3 H21 V21 H18 Z");

    private static ImageSource Glyph(string path)
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0,0,24,24))));
        group.Children.Add(new GeometryDrawing(Brushes.White, new Pen(Brushes.Black, 1.15), Geometry.Parse(path)));
        var drawing = new DrawingImage(group);
        drawing.Freeze();
        return drawing;
    }

    private static string Label(string key, string fallback) =>
        Application.Current?.TryFindResource(key) as string ?? fallback;

    internal static TaskbarItemInfo CreateTaskbar(ICommand previous, ICommand playPause, ICommand stop, ICommand next)
    {
        var info = new TaskbarItemInfo();
        info.ThumbButtonInfos.Add(new ThumbButtonInfo { Command = previous, ImageSource = Previous, DismissWhenClicked = false });
        info.ThumbButtonInfos.Add(new ThumbButtonInfo { Command = playPause, ImageSource = Play, DismissWhenClicked = false });
        info.ThumbButtonInfos.Add(new ThumbButtonInfo { Command = stop, ImageSource = Stop, DismissWhenClicked = false });
        info.ThumbButtonInfos.Add(new ThumbButtonInfo { Command = next, ImageSource = Next, DismissWhenClicked = false });
        return info;
    }

    internal static void Update(TaskbarItemInfo info, bool hasPlaylist, bool hasTrack, bool playing, double position, string? title)
    {
        var controls = info.ThumbButtonInfos;
        controls[0].Description = Label("PreviousLabel", "Previous");
        controls[1].Description = playing ? Label("PauseLabel", "Pause") : Label("PlayLabel", "Play");
        controls[1].ImageSource = playing ? Pause : Play;
        controls[2].Description = Label("StopLabel", "Stop");
        controls[3].Description = Label("NextLabel", "Next");
        controls[0].IsEnabled = controls[3].IsEnabled = hasTrack && hasPlaylist;
        controls[1].IsEnabled = hasPlaylist;
        controls[2].IsEnabled = hasTrack;
        var progress = double.IsFinite(position) ? Math.Clamp(position / 100, 0, 1) : 0;
        info.ProgressValue = hasTrack ? progress : 0;
        info.ProgressState = !hasTrack || (!playing && progress == 0) ? TaskbarItemProgressState.None :
            playing ? TaskbarItemProgressState.Normal : TaskbarItemProgressState.Paused;
        var description = string.IsNullOrWhiteSpace(title) ? Label("WindowTitle", "Music Player H") : title;
        info.Description = description.Length > 240 ? description[..240] : description;
    }
}
