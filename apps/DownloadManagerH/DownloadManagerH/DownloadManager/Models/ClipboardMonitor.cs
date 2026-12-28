using System;
using System.Windows.Threading;
using System.IO;
using System.Linq;

namespace DownloadManagerH.Models
{
    public class ClipboardMonitor
    {
        private readonly DispatcherTimer timer;
        private string lastClipboardUrl = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public event Action<string>? NewUrlFound;
        public ClipboardMonitor()
        {
            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += Timer_Tick;
        }
        public void Start()
        {
            if (!timer.IsEnabled)
                timer.Start();
        }
        public void Stop()
        {
            if (timer.IsEnabled)
                timer.Stop();
        }
        // Navigation URLs are not a download request. Clipboard monitoring is
        // opt-in and only suggests explicit, recognizable, public file links.
        // Signed/private URLs remain available through the manual Add dialog.
        public static string FilterClipboardText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > 16384) return string.Empty;
            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (lines.Length == 0 || lines.Length > 50) return string.Empty;
            foreach (var line in lines)
            {
                if (!Uri.TryCreate(line, UriKind.Absolute, out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp ||
                    uri.IsLoopback || uri.HostNameType != UriHostNameType.Dns ||
                    !uri.Host.Contains('.') || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
                    !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
                    return string.Empty;
                var extension = Path.GetExtension(uri.AbsolutePath).TrimStart('.');
                if (!Settings.DownloadableExtensions.Contains(extension)) return string.Empty;
            }
            return string.Join(Environment.NewLine, lines.Distinct(StringComparer.Ordinal));
        }
        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (!IsEnabled) return;
            try
            {
                var text = FilterClipboardText(System.Windows.Clipboard.GetText());
                if (!string.IsNullOrWhiteSpace(text))
                {
                    if (text != lastClipboardUrl)
                    {
                        lastClipboardUrl = text;
                        NewUrlFound?.Invoke(text);
                    }
                }
            }
            catch { }
        }
    }
} 