package ir.hsuite.companion;

import java.time.Duration;
import java.time.Instant;

/** Readable minute-level remaining time; no per-second Chronometer. */
final class WidgetMinuteLabel {
 private WidgetMinuteLabel(){}
 static String remaining(Instant now,Instant next){
   if(next==null)return "تا وقت بعد: نامشخص";
   long seconds=Math.max(0,Duration.between(now,next).getSeconds());
   long minutes=(seconds+59)/60;
   if(minutes==0 && next.isAfter(now))minutes=1;
   long hours=minutes/60,rest=minutes%60;
   String text=(hours>0?LocalCalendar.fa((int)hours)+" ساعت":"")+(hours>0&&rest>0?" و ":"")+(rest>0||hours==0?LocalCalendar.fa((int)rest)+" دقیقه":"");
   return "تا وقت بعد: "+text;
 }
}
