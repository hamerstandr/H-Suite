package ir.hsuite.companion;

/** Pure policy used for both the alarm receiver and the playback service. */
final class PrayerAlertPolicy {
 private PrayerAlertPolicy(){}
 enum DndMode { NORMAL, ALARMS_ONLY, PRIORITY, TOTAL_SILENCE, UNKNOWN }
 /** Never override DND. If priority policy cannot be read, Android's USAGE_ALARM routing decides. */
 static boolean dndBlocksAlarm(DndMode mode,Boolean priorityAllowsAlarm){
   return mode==DndMode.TOTAL_SILENCE||mode==DndMode.PRIORITY&&Boolean.FALSE.equals(priorityAllowsAlarm);
 }
 static String blockReason(boolean dndBlocksAlarm,int alarmVolume,boolean music,boolean call){
   if(music)return "موسیقی یا رسانه دیگری در حال پخش است";
   if(call)return "تماس تلفنی یا صوتی در جریان است";
   if(alarmVolume<=0)return "بلندی صدای هشدار صفر است";
   if(dndBlocksAlarm)return "در تنظیم مزاحم نشوید، صدای هشدار مجاز نیست";
   return "";
 }
 static int volumePercent(int configured){return Math.max(0,Math.min(100,configured));}
 static float volumeGain(int configured){return volumePercent(configured)/100f;}
 static boolean timely(long scheduled,long now){return scheduled>0&&now>=scheduled-30000&&now<=scheduled+15*60*1000L;}
 static boolean showFullScreen(boolean prayer,boolean optedIn,boolean permitted,boolean fallback){
   return prayer&&optedIn&&permitted&&!fallback;
 }
}
