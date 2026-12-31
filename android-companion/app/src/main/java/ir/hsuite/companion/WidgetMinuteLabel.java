package ir.hsuite.companion;

import java.time.Instant;
import java.time.ZoneId;

/** Minute-level status; no second-by-second Chronometer or network calls. */
final class WidgetMinuteLabel {
 private WidgetMinuteLabel(){}
 static String next(long now,ZoneId zone,boolean exact,boolean compact){
   if(!exact)return compact?"↻ تازه‌سازی":"↻ تازه‌سازی خودکار · تقریبی";
   String time=WidgetClockText.format(Instant.ofEpochMilli(WidgetClockText.nextMinute(now)).atZone(zone).toLocalTime(),1,0,false);
   return compact?"↻ "+time:"↻ تازه‌سازی بعدی "+time;
 }
}
