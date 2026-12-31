package ir.hsuite.companion;

/** Pure policy used for both the alarm receiver and the playback service. */
final class PrayerAlertPolicy {
 private PrayerAlertPolicy(){}
 static String blockReason(boolean normal,boolean dndClear,int alarmVolume,boolean music){
   if(!normal)return "گوشی در حالت بی‌صدا یا لرزش است";
   if(!dndClear)return "مزاحم نشوید فعال است";
   if(alarmVolume<=0)return "بلندی صدای هشدار صفر است";
   if(music)return "رسانه دیگری در حال پخش است";
   return "";
 }
 static boolean timely(long scheduled,long now){return scheduled>0&&now>=scheduled-30000&&now<=scheduled+15*60*1000L;}
 static boolean showFullScreen(boolean prayer,boolean optedIn,boolean permitted,boolean fallback){
   return prayer&&optedIn&&permitted&&!fallback;
 }
}
