using System;
using System.Diagnostics;
using System.IO;

namespace TrafficWatch.Services.Detail
{
    // Deliberately excludes interface names, addresses, packets, exception messages and stack traces.
    internal sealed class StartupStatus
    {
        private readonly object gate = new object();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly string path;
        private string phase = "startup";
        private string detail = "";
        private bool finished;
        internal StartupStatus(string? path = null)
        {
            this.path = path ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TrafficWatch", "startup-status.txt");
        }

        internal void Phase(string name, string detail = "")
        {
            lock (gate)
            {
                if (finished) return;
                phase = name;
                this.detail = detail;
                Write("running");
            }
        }

        internal void Error(string category)
        {
            lock (gate)
            {
                if (finished) return;
                detail = string.IsNullOrEmpty(detail) ? "error=" + category : detail + ";error=" + category;
                Write("running");
            }
        }

        internal void Finish(string result)
        {
            lock (gate)
            {
                if (finished) return;
                finished = true;
                Write(result);
            }
        }

        private void Write(string result)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var temp = path + ".tmp";
                File.WriteAllText(temp, $"timestamp_utc={DateTimeOffset.UtcNow:O}\nresult={result}\nphase={phase}\nelapsed_ms={clock.ElapsedMilliseconds}\ndetail={detail}\n");
                File.Move(temp, path, true);
            }
            catch (Exception ex) { Trace.TraceWarning("Startup status unavailable: {0}", ex.GetType().Name); }
        }
    }
}