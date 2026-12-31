using System;
using System.Collections.Generic;
using System.Linq;
using TrafficWatch.Services.Detail;

namespace TrafficWatch;
internal sealed record TrafficUsageRow(TrafficProcessIdentity? Identity, int? ProcessId, string Application,
    long UploadBytes, long DownloadBytes, double UploadRate, double DownloadRate, DateTime LastObservedUtc)
{
    public long TotalBytes => Usage.AddBytes(UploadBytes, DownloadBytes);
    public string PidText => ProcessId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "—";
    public string StateText => Identity == null ? "تأییدنشده • فقط نمایش" :
        Recent ? "مشاهدهٔ تازه" : "سابقه • فقط نمایش";
    internal bool Recent => Identity != null && DateTime.UtcNow >= LastObservedUtc && DateTime.UtcNow - LastObservedUtc <= TimeSpan.FromSeconds(4);
}
internal static class Usage
{
    private sealed record Counter(TrafficProcessIdentity? Identity, int? ProcessId, string Name, long Up, long Down, double UpRate, double DownRate, DateTime Last);
    private static readonly object Gate = new();
    private static readonly Dictionary<string,Counter> Totals = new();
    private const int MaxRows = 1024;
    // Called by the existing one-second capture timer. Do not inspect processes on the UI dispatcher.
    public static void Add(IEnumerable<UDOneItem> items, double intervalMs)
    {
        var now = DateTime.UtcNow;
        var updates = new List<Counter>();
        double seconds = double.IsFinite(intervalMs) && intervalMs > 0 ? intervalMs/1000 : 0;
        foreach (var item in items)
        {
            if (item.Upload <= 0 && item.Download <= 0) continue;
            var identity = LocalProcessControl.Capture(item.ProcessID);
            if (identity == null || item.VerifiedSampleStartUtc is not DateTime start ||
                item.VerifiedSocketSnapshotUtc is not DateTime snapshot ||
                !LocalProcessControl.EvidenceAllows(identity,start,snapshot,now))
                identity = null;
            int? pid = item.ProcessID > 4 ? item.ProcessID : null;
            string name = identity?.Name ?? (pid.HasValue ? "پردازش تأییدنشده" : "نامشخص / بدون شناسه");
            long up = Math.Max(0,item.Upload), down = Math.Max(0,item.Download);
            updates.Add(new Counter(identity,pid,name,up,down,seconds>0?up/seconds:0,seconds>0?down/seconds:0,now));
        }
        lock (Gate)
        {
            foreach (var update in updates)
            {
                string key = Key(update.Identity,update.ProcessId);
                if (Totals.TryGetValue(key,out var old))
                    Totals[key] = update with { Up = AddBytes(old.Up,update.Up), Down = AddBytes(old.Down,update.Down),
                        UpRate = old.Last==update.Last ? old.UpRate+update.UpRate : update.UpRate,
                        DownRate = old.Last==update.Last ? old.DownRate+update.DownRate : update.DownRate };
                else Totals[key] = update;
            }
            // Keep a bounded, session-local table. Do not persist or publish process identity.
            if (Totals.Count > MaxRows)
                foreach (var key in Totals.OrderBy(x=>x.Value.Last).Take(Totals.Count-MaxRows).Select(x=>x.Key).ToArray())
                    Totals.Remove(key);
        }
    }
    internal static long AddBytes(long a,long b) => b > long.MaxValue-a ? long.MaxValue : a+b;
    internal static string Key(TrafficProcessIdentity? identity,int? pid) => identity == null ? $"unknown:{pid}" :
        $"{identity.Pid}:{identity.CreatedFileTime}:{identity.ImagePath.ToUpperInvariant()}";
    internal static bool SameRow(TrafficUsageRow a, TrafficUsageRow b) => Key(a.Identity,a.ProcessId)==Key(b.Identity,b.ProcessId);
    internal static bool Matches(TrafficUsageRow row,string? query)
    {
        if(string.IsNullOrWhiteSpace(query))return true;
        string text = new string(query.Trim().Select(ch=>ch is >= '۰' and <= '۹'?(char)('0'+ch-'۰'):ch is >= '٠' and <= '٩'?(char)('0'+ch-'٠'):ch).ToArray());
        return row.Application.Contains(text,StringComparison.OrdinalIgnoreCase) || row.PidText.Contains(text,StringComparison.OrdinalIgnoreCase);
    }
    public static TrafficUsageRow[] Snapshot()
    {
        var now=DateTime.UtcNow;
        lock (Gate) return Totals.Values.OrderByDescending(x=>AddBytes(x.Up,x.Down)).Select(x=>
            new TrafficUsageRow(x.Identity,x.ProcessId,x.Name,x.Up,x.Down,
                now >= x.Last && now-x.Last <= TimeSpan.FromSeconds(2) ? x.UpRate:0,
                now >= x.Last && now-x.Last <= TimeSpan.FromSeconds(2) ? x.DownRate:0,x.Last)).ToArray();
    }
}
