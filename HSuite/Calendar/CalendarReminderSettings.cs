using System.IO;
using System.Text.Json;
namespace H.Calendar;

public sealed record CalendarReminderSettings
{
    public string City { get; init; } = "قم";
    public bool WidgetEnabled { get; init; }
    public bool WidgetPinned { get; init; }
    public double? WidgetX { get; init; }
    public double? WidgetY { get; init; }
    public bool AlertsEnabled { get; init; }
    public int PrayerMask { get; init; } = 7;
    public bool AudioEnabled { get; init; }
    public string AudioFile { get; init; } = "";
    public double Volume { get; init; } = .65;
    public CalendarReminderSettings Validated()
    {
        var city=CalendarPrayerTimes.Cities.FirstOrDefault(c=>c.Name==City)?.Name??CalendarPrayerTimes.Cities[0].Name;
        var file=PrayerAudioPath.IsLocal(AudioFile)?AudioFile:"";
        return this with {City=city,PrayerMask=PrayerMask&7,AudioFile=file,
            AudioEnabled=AudioEnabled&&file.Length>0,
            Volume=double.IsFinite(Volume)?Math.Clamp(Volume,0,1):.65,
            WidgetX=Coordinate(WidgetX),WidgetY=Coordinate(WidgetY)};
    }
    public CalendarReminderSettings ApplyUnsavedOptOut(CalendarReminderSettings requested) => this with {
        AlertsEnabled=AlertsEnabled&&requested.AlertsEnabled,AudioEnabled=AudioEnabled&&requested.AudioEnabled,
        WidgetEnabled=WidgetEnabled&&requested.WidgetEnabled,PrayerMask=PrayerMask&requested.PrayerMask,
        Volume=Math.Min(Volume,requested.Volume),AudioFile=requested.AudioFile.Length==0?"":AudioFile};
    static double? Coordinate(double? value)=>value is double v&&double.IsFinite(v)&&Math.Abs(v)<=50000?v:null;
}
public sealed class CalendarReminderStore(string path)
{
    public CalendarReminderSettings Load()
    {
        if(!File.Exists(path))return new();
        try{using var s=File.OpenRead(path);if(s.Length>65536)throw new InvalidDataException();
            return (JsonSerializer.Deserialize<CalendarReminderSettings>(s)??new()).Validated();}
        catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException or ArgumentException){return new();}
    }
    public void Save(CalendarReminderSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{using(var s=new FileStream(temp,FileMode.CreateNew)){JsonSerializer.Serialize(s,settings.Validated());s.Flush(true);}
            File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
public static class PrayerAudioPath
{
    // Choose only an explicit local media file; no network, URLs, streams or automatic downloading.
    public static bool IsLocal(string? path)
    {
        if(string.IsNullOrWhiteSpace(path)||path.Length>4096||path.StartsWith(@"\\")||path.Contains('\0'))return false;
        try{
            if(!Path.IsPathFullyQualified(path)||!Path.IsPathRooted(path)||path.Length<3||!char.IsAsciiLetter(path[0])||path[1]!=':'||path.IndexOf(':',2)>=0)return false;
            string ext=Path.GetExtension(path).ToLowerInvariant();
            return ext is ".wav" or ".mp3" or ".m4a" or ".wma" or ".aac";
        }catch(ArgumentException){return false;}
    }
    public static bool IsPlayable(string? path)
    {
        if(!IsLocal(path))return false;
        try{
            string full=Path.GetFullPath(path!);string root=Path.GetPathRoot(full)!;
            // Check mapped-drive type before touching the selected path, then reject all
            // junctions and links along the chain (including directory components).
            if(new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable))return false;
            string segment=root;
            foreach(string part in full[root.Length..].Split(Path.DirectorySeparatorChar,StringSplitOptions.RemoveEmptyEntries)){
                segment=Path.Combine(segment,part);if((File.GetAttributes(segment)&FileAttributes.ReparsePoint)!=0)return false;
            }
            var f=new FileInfo(full);return f.Exists&&f.Length>0&&f.Length<=100L*1024*1024;
        }
        catch{ return false; }
    }
}
public sealed record PrayerOccurrence(int Index,DateTimeOffset Instant,string City)
{
    public string Key=>City+"|"+Index+"|"+Instant.ToUniversalTime().Ticks;
    public string Name=>CalendarPrayerTimes.Labels[Index];
}
public sealed class PrayerReminderEngine
{
    static readonly (int Index,int Bit)[] Selected=[(0,1),(2,2),(4,4)];
    static readonly TimeSpan Grace=TimeSpan.FromSeconds(90);
    readonly Dictionary<string,DateTimeOffset> fired=new();
    DateTimeOffset? last;
    string? city;
    int previousMask;
    // On startup, changed setting, backwards clock or wake after a long gap, establish a new
    // baseline. Never play stale alarms repeatedly after sleep or clock corrections.
    public void Reset(DateTimeOffset now,CalendarPrayerTimes.City selected,bool enabled,int mask){last=now;city=selected.Name;previousMask=enabled?mask&7:0;}
    public IReadOnlyList<PrayerOccurrence> Advance(DateTimeOffset now,CalendarPrayerTimes.City selected,bool enabled,int mask)
    {
        mask=enabled?mask&7:0;
        var old=last;last=now;
        if(city!=selected.Name||previousMask!=mask)
        {city=selected.Name;previousMask=mask;return [];}
        if(mask==0||!old.HasValue||now<=old.Value||now-old.Value>Grace)return [];
        foreach(var k in fired.Where(x=>now-x.Value>TimeSpan.FromDays(7)).Select(x=>x.Key).ToArray())fired.Remove(k);
        List<PrayerOccurrence> due=[];
        if(CalendarPrayerTimes.IranDate(now) is not DateTime day)return due;
        foreach(var d in new[]{day.AddDays(-1),day,day.AddDays(1)})
        {
            var times=CalendarPrayerTimes.Calculate(d,selected);
            foreach(var (index,bit) in Selected)
            if((mask&bit)!=0&&times[index] is DateTimeOffset instant&&instant>old.Value&&instant<=now)
            {
                var occurrence=new PrayerOccurrence(index,instant,selected.Name);
                if(fired.TryAdd(occurrence.Key,now))due.Add(occurrence);
            }
        }
        return due.OrderBy(x=>x.Instant).ToArray();
    }
}
