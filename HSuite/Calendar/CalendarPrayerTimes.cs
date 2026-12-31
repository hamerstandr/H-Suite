using System.Globalization;
namespace H.Calendar;

// Port of the suite's existing offline Android PrayerTimes civil-day calculation.
// These approximate NOAA solar times are display-only, not a religious ruling,
// official calendar substitute or location collection. The optional reminder layer consumes the same instants.
public static class CalendarPrayerTimes
{
    public sealed record City(string Name,double Latitude,double Longitude){public override string ToString()=>Name;}
    public static readonly City[] Cities=[new("قم",34.64,50.88),new("تهران",35.69,51.39),new("مشهد",36.30,59.60),new("اصفهان",32.65,51.67),new("شیراز",29.59,52.58),new("تبریز",38.08,46.29),new("اهواز",31.32,48.67),new("رشت",37.28,49.58),new("کرج",35.84,50.94),new("یزد",31.90,54.36),new("کرمان",30.28,57.08),new("همدان",34.80,48.52),new("بندرعباس",27.18,56.27),new("زاهدان",29.50,60.86),new("اردبیل",38.25,48.30),new("ارومیه",37.55,45.08),new("کرمانشاه",34.31,47.07),new("بوشهر",28.97,50.84),new("اراک",34.09,49.70),new("ایلام",33.64,46.42),new("بجنورد",37.47,57.33),new("بیرجند",32.87,59.21),new("خرم‌آباد",33.43,48.34),new("زنجان",36.67,48.50),new("ساری",36.56,53.06),new("سمنان",35.57,53.39),new("سنندج",35.31,47),new("شهرکرد",32.32,50.86),new("قزوین",36.27,50),new("گرگان",36.84,54.44),new("یاسوج",30.67,51.59)];
    public static readonly string[] Labels=["اذان صبح","طلوع خورشید","اذان ظهر","غروب خورشید","اذان مغرب","نیمه‌شب شرعی"];
    static TimeZoneInfo? FindIran()
    {
        foreach(var name in new[]{"Iran Standard Time","Asia/Tehran"})
            try{return TimeZoneInfo.FindSystemTimeZoneById(name);}catch(TimeZoneNotFoundException){}catch(InvalidTimeZoneException){}
        return null;
    }
    static TimeZoneInfo? Iran=FindIran();
    internal static void RefreshIranTimeZone()=>Iran=FindIran();
    static double Rad(double degrees)=>degrees*Math.PI/180;
    static double Minutes(double latitude,double declination,double altitude)
    {
        var c=(Math.Sin(Rad(altitude))-Math.Sin(Rad(latitude))*Math.Sin(declination))/(Math.Cos(Rad(latitude))*Math.Cos(declination));
        return Math.Abs(c)>1?double.NaN:Math.Acos(c)*180/Math.PI*4;
    }
    static DateTimeOffset?[] Solar(DateTime day,City city)
    {
        var result=new DateTimeOffset?[5];
        if(Iran==null)return result;
        double gamma=2*Math.PI/(DateTime.IsLeapYear(day.Year)?366:365)*(day.DayOfYear-1);
        double eq=229.18*(.000075+.001868*Math.Cos(gamma)-.032077*Math.Sin(gamma)-.014615*Math.Cos(2*gamma)-.040849*Math.Sin(2*gamma));
        double decl=.006918-.399912*Math.Cos(gamma)+.070257*Math.Sin(gamma)-.006758*Math.Cos(2*gamma)+.000907*Math.Sin(2*gamma)-.002697*Math.Cos(3*gamma)+.00148*Math.Sin(3*gamma);
        double noon=720-4*city.Longitude-eq;
        double rise=Minutes(city.Latitude,decl,-.833),dawn=Minutes(city.Latitude,decl,-17.7),maghrib=Minutes(city.Latitude,decl,-4.5);
        double[] offsets=[noon-dawn,noon-rise,noon,noon+rise,noon+maghrib];
        for(int i=0;i<offsets.Length;i++)if(double.IsFinite(offsets[i]))
        {
            var instant=new DateTimeOffset(DateTime.SpecifyKind(day.Date,DateTimeKind.Utc)).AddMinutes(Math.Floor(offsets[i]+.5));
            var local=TimeZoneInfo.ConvertTime(instant,Iran);
            if(local.Date<day.Date)instant=instant.AddDays(1);else if(local.Date>day.Date)instant=instant.AddDays(-1);
            result[i]=instant;
        }
        return result;
    }
    public static DateTimeOffset?[] Calculate(DateTime day,City city)
    {
        var solar=Solar(day,city);var values=new DateTimeOffset?[6];Array.Copy(solar,values,solar.Length);
        if(solar[3] is DateTimeOffset sunset&&Solar(day.AddDays(1),city)[0] is DateTimeOffset dawn&&dawn>sunset)
            values[5]=sunset.AddTicks((dawn-sunset).Ticks/2);
        return values;
    }
    public static DateTimeOffset? IranLocal(DateTimeOffset instant)=>Iran==null?null:TimeZoneInfo.ConvertTime(instant,Iran);
    public static DateTime? IranDate(DateTimeOffset instant)=>IranLocal(instant)?.Date;
    public static PrayerOccurrence? Next(DateTimeOffset now,City city)
    {
        if(IranDate(now) is not DateTime day)return null;
        List<PrayerOccurrence> candidates=[];
        foreach(var date in new[]{day.AddDays(-1),day,day.AddDays(1)})
        {
            var times=Calculate(date,city);
            for(int i=0;i<times.Length;i++)if(times[i] is DateTimeOffset instant&&instant>now)candidates.Add(new(i,instant,city.Name));
        }
        return candidates.OrderBy(t=>t.Instant).FirstOrDefault();
    }
    public static string Display(DateTimeOffset? instant)=>instant.HasValue&&Iran!=null?
        CalendarData.Fa(TimeZoneInfo.ConvertTime(instant.Value,Iran).ToString("HH:mm",CultureInfo.InvariantCulture)):"—";
}
