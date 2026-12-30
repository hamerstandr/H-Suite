using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace H.Calendar;

// Only the current year is served by this public page; never trust a requested year
// or calculate Iranian lunar observances from an approximate Hijri algorithm.
public sealed record OccasionSnapshot(int Year,DateTimeOffset UpdatedUtc,Occasion[] Events)
{
    public const string Source = "https://www.time.ir/event-year";
}

public static class AnnualOccasionCrawler
{
    const int MaxBytes = 2_500_000;
    static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);
    static Match Match(string html,string pattern)=>Regex.Match(html,pattern,RegexOptions.Singleline|RegexOptions.IgnoreCase,RegexTimeout);
    static string Plain(string value)
    {
        var cleaned=WebUtility.HtmlDecode(Regex.Replace(value,@"<[^>]*>","",RegexOptions.None,RegexTimeout));
        return Regex.Replace(cleaned,@"\s+"," ",RegexOptions.None,RegexTimeout).Trim();
    }
    static string Normalize(string s)=>new string(s.Normalize(NormalizationForm.FormKC).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray()).Replace('ي','ی').Replace('ك','ک');
    public static int TehranYear(DateTimeOffset utc)
    {
        var zone=TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        return CalendarData.Parts(TimeZoneInfo.ConvertTime(utc,zone).Date).Year;
    }
    public static OccasionSnapshot Parse(string page,int expectedYear,DateTimeOffset current)
    {
        if(page.Length>MaxBytes)throw new InvalidDataException("Annual page too large.");
        var input=Match(page,@"<input\b[^>]*\bid=""year""[^>]*>");
        var actual=Match(input.Value,@"\bvalue=""([0-9]{4})""");
        if(!actual.Success||!int.TryParse(actual.Groups[1].Value,out int year)||year!=expectedYear)throw new InvalidDataException("Annual page year mismatch.");
        var result=new List<Occasion>();
        var rows=Regex.Matches(page,@"<div\s+class=""Yr-jba_root"">(.*?)</div>",RegexOptions.Singleline,RegexTimeout);
        if(rows.Count is <120 or >900)throw new InvalidDataException("Annual page row count invalid.");
        foreach(Match row in rows)
        {
            var date=Match(row.Groups[1].Value,@"<span\s+class=""(Yr-jba_root__date[^""]*)"">(.*?)</span>");
            var title=Match(row.Groups[1].Value,@"<span\s+class=""oeYmpW_title[^""]*"">(.*?)</span>");
            var eventClass=Match(row.Groups[1].Value,@"<span\s+class=""(Yr-jba_root__event[^""]*)"">");
            if(!date.Success||!title.Success||!eventClass.Success)throw new InvalidDataException("Annual page layout changed.");
            var d=Match(Plain(date.Groups[2].Value),@"^([0-9]{1,2})\s+(.+)$");
            if(!d.Success||!int.TryParse(d.Groups[1].Value,out int day))throw new InvalidDataException("Invalid day.");
            var monthName=Normalize(d.Groups[2].Value);
            if(monthName=="امرداد")monthName="مرداد";
            var month=Array.FindIndex(CalendarData.Months,x=>Normalize(x)==monthName)+1;
            var name=Plain(title.Groups[1].Value);
            var other=Match(row.Groups[1].Value,@"<span\s+class=""(Yr-jba_root__otherBase[^""]*)"">(.*?)</span>");
            var religious=other.Success&&!other.Groups[1].Value.Contains("Yr-jba_root__en",StringComparison.Ordinal)
                && Plain(other.Groups[2].Value).Any(c=>c is >= '\u0600' and <= '\u06ff');
            var holiday=eventClass.Groups[1].Value.Contains("Yr-jba_root__event__holiday",StringComparison.Ordinal);
            if(month==0||day<1||day>CalendarData.Days(year,month)||!SafeTitle(name))throw new InvalidDataException("Invalid occasion.");
            result.Add(new(month,day,name,holiday,religious));
        }
        var snapshot=new OccasionSnapshot(year,current,result.Distinct().OrderBy(x=>x.Month).ThenBy(x=>x.Day).ToArray());
        Validate(snapshot,year,current);
        return snapshot;
    }
    static bool SafeTitle(string? title)=>title is {Length:>0 and <=240}&&!title.Any(c=>char.IsControl(c)||c is '<' or '>');
    public static void Validate(OccasionSnapshot s,int year,DateTimeOffset now)
    {
        if(s.Year!=year||year is <1300 or >1578||s.UpdatedUtc>now.AddMinutes(5)||s.UpdatedUtc.Year<2020||s.Events is not {Length:>=120 and <=900})throw new InvalidDataException("Invalid snapshot.");
        if(s.Events.Any(x=>x==null||x.Month is <1 or >12||x.Day<1||x.Day>CalendarData.Days(year,x.Month)||!SafeTitle(x.Title))||s.Events.Distinct().Count()!=s.Events.Length)throw new InvalidDataException("Invalid or duplicate occasions.");
        if(Enumerable.Range(1,12).Any(m=>s.Events.Count(x=>x.Month==m)<5)||s.Events.Count(x=>x.Religious)<10||s.Events.Count(x=>x.Holiday)<15)throw new InvalidDataException("Incomplete annual calendar.");
        // Stable statutory holidays are an additional structural sanity check, not an
        // assertion that this independent publisher is the official legal authority.
        if(new[]{1,2,3,4,12,13}.Any(d=>!s.Events.Any(x=>x.Month==1&&x.Day==d&&x.Holiday)))throw new InvalidDataException("Missing fixed holiday anchors.");
    }
    public static async Task<OccasionSnapshot> FetchAsync(DateTimeOffset current,CancellationToken cancel)
    {
        using var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false,AutomaticDecompression=DecompressionMethods.All};
        using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(20)};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("HCalendar/1.2 (+https://github.com/hamerstandr/H-Suite)");
        using var response=await client.GetAsync(OccasionSnapshot.Source,HttpCompletionOption.ResponseHeadersRead,cancel);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentType?.MediaType!="text/html"||response.Content.Headers.ContentLength>MaxBytes)throw new InvalidDataException("Unexpected source response.");
        await using var stream=await response.Content.ReadAsStreamAsync(cancel);
        using var buffer=new MemoryStream();
        var chunk=new byte[16384];
        while(true){var n=await stream.ReadAsync(chunk,cancel);if(n==0)break;if(buffer.Length+n>MaxBytes)throw new InvalidDataException("Annual page too large.");buffer.Write(chunk,0,n);}
        return Parse(new UTF8Encoding(false,true).GetString(buffer.ToArray()),TehranYear(current),current);
    }
}

public sealed class OccasionCache
{
    readonly string folder;
    public OccasionCache(string folder)=>this.folder=folder;
    string PathFor(int year)=>Path.Combine(folder,$"occasions-{year}.json");
    public OccasionSnapshot? Load(int year,DateTimeOffset now)
    {
        try{
            var path=PathFor(year);if(!File.Exists(path))return null;
            using var stream=File.OpenRead(path);
            if(stream.Length>512*1024)return null;
            var s=JsonSerializer.Deserialize<OccasionSnapshot>(stream);
            if(s==null)return null;AnnualOccasionCrawler.Validate(s,year,now);return s;
        }catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException){return null;}
    }
    public void Save(OccasionSnapshot s,DateTimeOffset now)
    {
        AnnualOccasionCrawler.Validate(s,s.Year,now);
        Directory.CreateDirectory(folder);
        var path=PathFor(s.Year);var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{using(var f=new FileStream(tmp,FileMode.CreateNew)){JsonSerializer.Serialize(f,s);f.Flush(true);}File.Move(tmp,path,true);}
        finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    public bool AutoEnabled
    {
        get{try{return !File.Exists(Path.Combine(folder,"auto-disabled"));}catch(IOException){return false;}}
        set{Directory.CreateDirectory(folder);var path=Path.Combine(folder,"auto-disabled");if(value){if(File.Exists(path))File.Delete(path);}else File.WriteAllText(path,"disabled");}
    }
    public bool Due(int year,DateTimeOffset now)=>Load(year,now) is not { } last||now-last.UpdatedUtc>=TimeSpan.FromHours(24);
}
