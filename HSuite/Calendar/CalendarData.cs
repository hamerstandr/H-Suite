using System.Globalization;
using System.IO;
using System.Text.Json;
namespace H.Calendar;

public record CalendarEntry(Guid Id,DateTime Day,string Title,string Note,bool IsNote)
{
    public override string ToString() => (IsNote ? "یادداشت: " : "رویداد: ") + Title;
}
public record Occasion(int Month,int Day,string Title,bool Holiday,bool Religious);
public static class CalendarData
{
    static readonly PersianCalendar Calendar = new();
    public static readonly string[] Months = ["فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"];
    public static DateTime Date(int year,int month,int day) => Calendar.ToDateTime(year,month,day,0,0,0,0);
    public static (int Year,int Month,int Day) Parts(DateTime day) => (Calendar.GetYear(day),Calendar.GetMonth(day),Calendar.GetDayOfMonth(day));
    public static int Days(int year,int month) => Calendar.GetDaysInMonth(year,month);
    public static string Fa(object number) => string.Concat(number.ToString()!.Select(c=>c is >= '0' and <= '9' ? (char)('۰'+c-'0') : c));
    public static string Persian(DateTime day) { var d=Parts(day);return Fa(d.Day)+" "+Months[d.Month-1]+" "+Fa(d.Year); }
    // Curated factual subset of the published official calendar. Only these two years
    // have official lunar mapping; no theoretical Hijri conversion is passed off as official.
    static readonly Occasion[] National = [
        new(1,1,"نوروز",true,false),new(1,2,"نوروز",true,false),new(1,3,"نوروز",true,false),new(1,4,"نوروز",true,false),
        new(1,12,"روز جمهوری اسلامی ایران",true,false),new(1,13,"روز طبیعت",true,false),new(1,25,"بزرگداشت عطار",false,false),
        new(1,29,"روز ارتش",false,false),new(2,1,"بزرگداشت سعدی",false,false),new(2,10,"روز ملی خلیج فارس",false,false),
        new(2,12,"روز معلم",false,false),new(2,25,"بزرگداشت فردوسی",false,false),new(2,28,"بزرگداشت خیام",false,false),
        new(3,3,"آزادسازی خرمشهر",false,false),new(3,14,"رحلت امام خمینی",true,false),new(3,15,"قیام ۱۵ خرداد",true,false),
        new(4,14,"روز قلم",false,false),new(5,17,"روز خبرنگار",false,false),new(6,1,"روز پزشک",false,false),
        new(6,21,"روز سینما",false,false),new(6,27,"روز شعر و ادب فارسی",false,false),new(7,8,"بزرگداشت مولوی",false,false),
        new(7,20,"بزرگداشت حافظ",false,false),new(7,26,"روز ورزش",false,false),new(8,13,"روز دانش‌آموز",false,false),
        new(8,24,"روز کتاب و کتاب‌خوانی",false,false),new(9,16,"روز دانشجو",false,false),new(9,25,"روز پژوهش",false,false),
        new(9,30,"شب یلدا",false,false),new(10,19,"قیام مردم قم",false,false),new(11,12,"آغاز دهه فجر",false,false),
        new(11,22,"پیروزی انقلاب اسلامی",true,false),new(12,5,"روز مهندس",false,false),new(12,15,"روز درختکاری",false,false),
        new(12,29,"ملی‌شدن صنعت نفت ایران",true,false)];
    static readonly Occasion[] Religious1405 = [
        R(1,1,"عید فطر",true),R(1,2,"تعطیلی عید فطر",true),R(1,25,"شهادت امام صادق (ع)",true),
        R(1,30,"ولادت حضرت معصومه (س)"),R(2,4,"بزرگداشت شاهچراغ"),R(2,9,"ولادت امام رضا (ع)"),
        R(2,27,"شهادت امام جواد (ع)"),R(2,28,"ازدواج حضرت علی (ع) و حضرت زهرا (س)"),R(3,3,"شهادت امام باقر (ع)"),
        R(3,5,"روز عرفه"),R(3,6,"عید قربان",true),R(3,11,"ولادت امام هادی (ع)"),R(3,14,"عید غدیر",true),
        R(3,16,"ولادت امام کاظم (ع)"),R(3,20,"روز مباهله"),R(3,26,"آغاز محرم"),R(4,3,"تاسوعا",true),
        R(4,4,"عاشورا",true),R(4,6,"شهادت امام سجاد (ع)"),R(4,31,"شهادت امام حسن (ع) به روایتی"),
        R(5,13,"اربعین",true),R(5,21,"رحلت پیامبر (ص) و شهادت امام حسن (ع)",true),R(5,22,"شهادت امام رضا (ع)",true),
        R(5,30,"شهادت امام حسن عسکری (ع)؛ آغاز امامت حضرت مهدی (عج)",true),R(6,3,"میلاد پیامبر (ص) به روایت اهل سنت"),
        R(6,8,"میلاد پیامبر (ص) و امام صادق (ع)",true),R(6,29,"ولادت امام حسن عسکری (ع)"),R(6,31,"وفات حضرت معصومه (س)"),
        R(7,24,"ولادت حضرت زینب (س) و روز پرستار"),R(8,2,"شهادت حضرت زهرا (س) به روایتی"),R(8,22,"شهادت حضرت زهرا (س)",true),
        R(9,9,"ولادت حضرت زهرا (س) و روز مادر"),R(9,20,"ولادت امام باقر (ع)"),R(9,22,"شهادت امام هادی (ع)"),
        R(9,29,"ولادت امام جواد (ع)"),R(10,2,"ولادت امام علی (ع) و روز پدر",true),R(10,14,"شهادت امام کاظم (ع)"),
        R(10,16,"مبعث",true),R(10,22,"ولادت امام حسین (ع)"),R(10,23,"ولادت حضرت عباس (ع)"),R(10,24,"ولادت امام سجاد (ع)"),
        R(10,30,"ولادت حضرت علی‌اکبر (ع)"),R(11,4,"نیمه شعبان",true),R(11,19,"آغاز رمضان"),R(12,3,"ولادت امام حسن (ع)"),
        R(12,6,"شب قدر"),R(12,8,"شب قدر"),R(12,7,"ضربت خوردن امام علی (ع)"),R(12,9,"شهادت امام علی (ع)",true),R(12,10,"شب قدر"),R(12,14,"روز قدس"),
        R(12,19,"عید فطر",true),R(12,20,"تعطیلی عید فطر",true)];
    static readonly Occasion[] Religious1406 = [
        R(1,14,"شهادت امام صادق (ع)",true),R(1,19,"ولادت حضرت معصومه (س)"),R(1,24,"بزرگداشت شاهچراغ"),R(1,29,"ولادت امام رضا (ع)"),
        R(2,17,"شهادت امام جواد (ع)"),R(2,18,"ازدواج حضرت علی (ع) و حضرت زهرا (س)"),R(2,24,"شهادت امام باقر (ع)"),
        R(2,26,"روز عرفه"),R(2,27,"عید قربان",true),R(3,1,"ولادت امام هادی (ع)"),R(3,4,"عید غدیر",true),
        R(3,6,"ولادت امام کاظم (ع)"),R(3,10,"روز مباهله"),R(3,16,"آغاز محرم"),R(3,24,"تاسوعا",true),
        R(3,25,"عاشورا",true),R(3,27,"شهادت امام سجاد (ع)"),R(5,3,"اربعین",true),
        R(5,11,"رحلت پیامبر (ص) و شهادت امام حسن (ع)",true),R(5,12,"شهادت امام رضا (ع)",true),
        R(5,20,"شهادت امام حسن عسکری (ع)؛ آغاز امامت حضرت مهدی (عج)",true),R(5,24,"میلاد پیامبر (ص) به روایت اهل سنت"),
        R(5,29,"میلاد پیامبر (ص) و امام صادق (ع)",true),R(6,19,"ولادت امام حسن عسکری (ع)"),R(6,21,"وفات حضرت معصومه (س)"),
        R(7,14,"ولادت حضرت زینب (س) و روز پرستار"),R(7,22,"شهادت حضرت زهرا (س) به روایتی"),R(8,12,"شهادت حضرت زهرا (س)",true),
        R(8,22,"وفات حضرت ام‌البنین (س)"),R(8,29,"ولادت حضرت زهرا (س) و روز مادر"),R(9,9,"ولادت امام باقر (ع)"),
        R(9,11,"شهادت امام هادی (ع)"),R(9,18,"ولادت امام جواد (ع)"),R(9,21,"ولادت امام علی (ع) و روز پدر",true),
        R(9,23,"وفات حضرت زینب (س)"),R(10,3,"شهادت امام کاظم (ع)"),R(10,5,"مبعث",true),
        R(10,11,"ولادت امام حسین (ع)"),R(10,12,"ولادت حضرت عباس (ع)"),R(10,13,"ولادت امام سجاد (ع)"),
        R(10,19,"ولادت حضرت علی‌اکبر (ع)"),R(10,23,"نیمه شعبان",true),R(11,8,"آغاز رمضان"),R(11,22,"ولادت امام حسن (ع)"),
        R(11,25,"شب قدر"),R(11,27,"شب قدر"),R(11,28,"شهادت امام علی (ع)",true),R(11,29,"شب قدر"),
        R(12,6,"روز قدس"),R(12,8,"عید فطر",true),R(12,9,"تعطیلی عید فطر",true)];
    static Occasion R(int m,int d,string title,bool holiday=false) => new(m,d,title,holiday,true);
    public static bool HasOfficialYear(int year)=>year is 1405 or 1406;
    public static IEnumerable<Occasion> Occasions(int year,int month,int day) =>
        National.Concat(year==1405?Religious1405:year==1406?Religious1406:[]).Where(x=>x.Month==month&&x.Day==day);
}
public sealed class CalendarStore
{
    readonly string file;
    public string OccasionsFolder=>Path.Combine(Path.GetDirectoryName(file)!, "occasions");
    public CalendarStore(string path) => file=path;
    public List<CalendarEntry> Load()
    {
        if(!File.Exists(file))return [];
        using var s=File.OpenRead(file);
        if(s.Length>8*1024*1024)throw new InvalidDataException("Calendar data exceeds limit.");
        var list=JsonSerializer.Deserialize<List<CalendarEntry>>(s)??throw new InvalidDataException("Calendar data invalid.");
        if(list.Count>10000 || list.Any(x=>!Valid(x))||list.Select(x=>x.Id).Distinct().Count()!=list.Count)
            throw new InvalidDataException("Calendar records invalid.");
        return list;
    }
    static bool Valid(CalendarEntry x)=>x.Id!=Guid.Empty&&x.Day.Date==x.Day&&x.Day.Year is >=1900 and <=2200&&
        !string.IsNullOrWhiteSpace(x.Title)&&x.Title.Length<=160&&!x.Title.Contains('\n')&&!x.Title.Contains('\r')&&x.Note!=null&&x.Note.Length<=4000;
    public void Save(List<CalendarEntry> entries)
    {
        if(entries.Count>10000 || entries.Any(x=>!Valid(x))||entries.Select(x=>x.Id).Distinct().Count()!=entries.Count)
            throw new InvalidDataException("Calendar records invalid.");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try { using(var s=new FileStream(tmp,FileMode.CreateNew)){JsonSerializer.Serialize(s,entries);s.Flush(true);}
            File.Move(tmp,file,true);
        } finally { if(File.Exists(tmp))File.Delete(tmp); }
    }
}
