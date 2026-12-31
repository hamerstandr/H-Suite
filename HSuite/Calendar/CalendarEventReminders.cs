using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
namespace H.Calendar;

public sealed record EventReminderPreference(Guid EventId,int Minute);
public sealed record WindowsCalendarPreferences
{
    public bool TrayEnabled { get; init; }
    public bool RemindersEnabled { get; init; }
    public bool ShowTitles { get; init; }
    public List<EventReminderPreference> Reminders { get; init; } = [];
    public List<string> Delivered { get; init; } = [];
    public WindowsCalendarPreferences Validated()
    {
        var reminders=(Reminders??[]).Where(x=>x!=null&&x.EventId!=Guid.Empty&&x.Minute is >=0 and <1440)
            .GroupBy(x=>x.EventId).Select(g=>g.Last()).Take(512).ToList();
        var delivered=(Delivered??[]).Where(EventReminderOccurrence.ValidKey).Distinct(StringComparer.Ordinal).TakeLast(1024).ToList();
        return this with {Reminders=reminders,Delivered=delivered};
    }
    public WindowsCalendarPreferences ApplyUnsavedOptOut(WindowsCalendarPreferences requested)
    {
        // A failed write cannot enable a reminder, and opt-outs take effect now.
        var keep=requested.Reminders.ToDictionary(x=>x.EventId);
        return this with {TrayEnabled=TrayEnabled&&requested.TrayEnabled,RemindersEnabled=RemindersEnabled&&requested.RemindersEnabled,ShowTitles=ShowTitles&&requested.ShowTitles,
            Reminders=Reminders.Where(x=>keep.TryGetValue(x.EventId,out var newer)&&newer.Minute==x.Minute).ToList()};
    }
}
public sealed class WindowsCalendarPreferenceStore(string path)
{
    public WindowsCalendarPreferences Load()
    {
        if(!File.Exists(path))return new();
        try{using var stream=File.OpenRead(path);if(stream.Length>256*1024)throw new InvalidDataException();
            return (JsonSerializer.Deserialize<WindowsCalendarPreferences>(stream)??new()).Validated();}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException){return new();}
    }
    public void Save(WindowsCalendarPreferences prefs)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{using(var stream=new FileStream(temp,FileMode.CreateNew)){JsonSerializer.Serialize(stream,prefs.Validated());stream.Flush(true);}
            File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
public sealed record EventReminderOccurrence(CalendarEntry Entry,int Minute,DateTimeOffset Instant)
{
    public string Key=>Entry.Id.ToString("N")+"|"+Entry.Day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+"|"+Minute.ToString(CultureInfo.InvariantCulture);
    internal static bool ValidKey(string? key)
    {
        if(key==null||key.Length>48)return false;var p=key.Split('|');
        return p.Length==3&&Guid.TryParseExact(p[0],"N",out var id)&&id!=Guid.Empty&&DateTime.TryParseExact(p[1],"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)
            &&int.TryParse(p[2],NumberStyles.None,CultureInfo.InvariantCulture,out int minute)&&minute is >=0 and <1440;
    }
}
public static class EventReminderTime
{
    public static bool TryMinute(string? value,out int minute)
    {
        minute=0;if(string.IsNullOrWhiteSpace(value)||value.Length>10)return false;
        var text=value.Trim().Select(c=>c is >= '۰' and <= '۹'?(char)('0'+c-'۰'):c is >= '٠' and <= '٩'?(char)('0'+c-'٠'):c).ToArray();
        var parts=new string(text).Split(':');
        if(parts.Length!=2||parts[0].Length is <1 or >2||parts[1].Length!=2||
            !int.TryParse(parts[0],NumberStyles.None,CultureInfo.InvariantCulture,out int h)||!int.TryParse(parts[1],NumberStyles.None,CultureInfo.InvariantCulture,out int m)||h is <0 or >23||m is <0 or >59)return false;
        minute=h*60+m;return true;
    }
    public static string Display(int minute)=>CalendarData.Fa((minute/60).ToString("00",CultureInfo.InvariantCulture)+":"+(minute%60).ToString("00",CultureInfo.InvariantCulture));
    public static DateTimeOffset? Resolve(DateTime day,int minute,TimeZoneInfo zone)
    {
        if(minute is <0 or >=1440)return null;
        var wall=DateTime.SpecifyKind(day.Date.AddMinutes(minute),DateTimeKind.Unspecified);
        if(zone.IsInvalidTime(wall))return null; // skipped DST hour: never guess
        var offset=zone.IsAmbiguousTime(wall)?zone.GetAmbiguousTimeOffsets(wall).Max():zone.GetUtcOffset(wall); // earlier of repeated hour
        return new DateTimeOffset(wall,offset).ToUniversalTime();
    }
}
public sealed class EventReminderEngine
{
    DateTimeOffset? last;
    string? zoneKey;
    bool enabled;
    readonly HashSet<string> fired=new(StringComparer.Ordinal);
    static string ZoneKey(TimeZoneInfo zone,DateTimeOffset now)=>zone.Id+"|"+zone.GetUtcOffset(now).Ticks;
    public void Reset(DateTimeOffset now,TimeZoneInfo zone,bool active)
    {last=now;zoneKey=ZoneKey(zone,now);enabled=active;}
    public IReadOnlyList<EventReminderOccurrence> Advance(DateTimeOffset now,TimeZoneInfo zone,IReadOnlyList<CalendarEntry> entries,WindowsCalendarPreferences prefs)
    {
        var previous=last;var oldZone=zoneKey;var oldEnabled=enabled;
        Reset(now,zone,prefs.RemindersEnabled);
        if(!enabled||!oldEnabled||previous==null||oldZone!=zoneKey||now<=previous.Value||now-previous.Value>TimeSpan.FromSeconds(90))return [];
        var known=entries.Where(x=>!x.IsNote).GroupBy(x=>x.Id).ToDictionary(g=>g.Key,g=>g.First());
        var saved=new HashSet<string>(prefs.Delivered,StringComparer.Ordinal);
        List<EventReminderOccurrence> due=[];
        foreach(var pref in prefs.Reminders)
        {
            if(!known.TryGetValue(pref.EventId,out var entry))continue;
            var instant=EventReminderTime.Resolve(entry.Day,pref.Minute,zone);
            if(instant==null||instant.Value<=previous||instant.Value>now)continue;
            var occurrence=new EventReminderOccurrence(entry,pref.Minute,instant.Value);
            if(!saved.Contains(occurrence.Key)&&fired.Add(occurrence.Key))due.Add(occurrence);
        }
        return due.OrderBy(x=>x.Instant).ToArray();
    }
}
public enum EventDeliveryStatus { AlreadyRecorded,SaveFailed,Suppressed,Submitted }
public sealed class EventReminderRuntime
{
    readonly EventReminderEngine engine=new();
    public bool Active {get;private set;}
    public void Start(DateTimeOffset now,TimeZoneInfo zone,WindowsCalendarPreferences prefs){Active=true;engine.Reset(now,zone,prefs.RemindersEnabled);}
    public void ResetClock(DateTimeOffset now,TimeZoneInfo zone,WindowsCalendarPreferences prefs){if(Active)engine.Reset(now,zone,prefs.RemindersEnabled);}
    public void Shutdown(){Active=false;}
    public IReadOnlyList<EventReminderOccurrence> Tick(DateTimeOffset now,TimeZoneInfo zone,IReadOnlyList<CalendarEntry> entries,WindowsCalendarPreferences prefs)
        => Active?engine.Advance(now,zone,entries,prefs):[];
    public static (EventDeliveryStatus Status,WindowsCalendarPreferences Preferences) Deliver(EventReminderOccurrence occurrence,WindowsCalendarPreferences prefs,
        Func<WindowsCalendarPreferences,bool> save,Func<EventReminderOccurrence,bool> notify)
    {
        if(prefs.Delivered.Contains(occurrence.Key,StringComparer.Ordinal))return (EventDeliveryStatus.AlreadyRecorded,prefs);
        var updated=(prefs with {Delivered=prefs.Delivered.Append(occurrence.Key).TakeLast(1024).ToList()}).Validated();
        // Record before a one-off native notification. A write failure is fail-closed, not a duplicate after reboot.
        if(!save(updated))return (EventDeliveryStatus.SaveFailed,prefs);
        return (notify(occurrence)?EventDeliveryStatus.Submitted:EventDeliveryStatus.Suppressed,updated);
    }
}
public static class CalendarIcs
{
    public static string Export(CalendarEntry entry,DateTimeOffset timestamp)
    {
        if(entry.IsNote||entry.Id==Guid.Empty||string.IsNullOrWhiteSpace(entry.Title)||entry.Title.Length>160)throw new InvalidDataException("Only saved events can be exported.");
        var lines=new[]{"BEGIN:VCALENDAR","VERSION:2.0","PRODID:-//H Suite//H.Calendar//FA","CALSCALE:GREGORIAN","BEGIN:VEVENT",
            "UID:"+entry.Id.ToString("N")+"@hsuite.local",
            "DTSTAMP:"+timestamp.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture),
            "DTSTART;VALUE=DATE:"+entry.Day.ToString("yyyyMMdd",CultureInfo.InvariantCulture),
            "DTEND;VALUE=DATE:"+entry.Day.AddDays(1).ToString("yyyyMMdd",CultureInfo.InvariantCulture),
            "SUMMARY:"+Escape(new string(entry.Title.Select(c=>char.IsControl(c)&&c is not ('\r' or '\n')?' ':c).ToArray())),"END:VEVENT","END:VCALENDAR"};
        return string.Concat(lines.Select(Fold));
    }
    static string Escape(string value)=>value.Replace("\\","\\\\").Replace("\r\n","\\n").Replace("\r","\\n").Replace("\n","\\n").Replace(";","\\;").Replace(",","\\,");
    // RFC 5545 folding: at most 75 UTF-8 octets per physical line, never split a rune.
    static string Fold(string value)
    {
        StringBuilder b=new();int bytes=0;
        foreach(var rune in value.EnumerateRunes()){
            if(bytes+rune.Utf8SequenceLength>75){b.Append("\r\n ");bytes=1;}
            b.Append(rune.ToString());bytes+=rune.Utf8SequenceLength;}
        return b.Append("\r\n").ToString();
    }
}
