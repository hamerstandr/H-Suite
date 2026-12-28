using System;
using System.Globalization;
using System.Linq;

namespace DownloadManagerH.Models
{
    public static class DownloadSchedule
    {
        public static bool TryParseLocal(DateTime? date,string time,DateTime now,out DateTime result)
        {
            result=default;
            if(date is null||string.IsNullOrWhiteSpace(time))return false;
            var normalized=new string(time.Trim().Select(c=>char.GetUnicodeCategory(c)==UnicodeCategory.DecimalDigitNumber
                ? (char)('0'+(int)char.GetNumericValue(c)) : c).ToArray());
            if(!TimeSpan.TryParseExact(normalized,@"hh\:mm",CultureInfo.InvariantCulture,out var parsed)
                || parsed<TimeSpan.Zero||parsed>=TimeSpan.FromDays(1))return false;
            result=DateTime.SpecifyKind(date.Value.Date+parsed,DateTimeKind.Local);
            return result>now && !TimeZoneInfo.Local.IsInvalidTime(result);
        }
        public static bool IsDue(DownloadItem item,DateTime now)=>
            item.Status==DownloadStatus.Pending && item.ScheduledTime is DateTime time && time<=now;
    }
}