package ir.hsuite.companion;

import java.time.LocalTime;
import java.util.Locale;

/** Locale-independent actual clock text for native previews and app-rendered widgets. */
final class WidgetClockText {
 private WidgetClockText(){}
 static String format(LocalTime time,int script,int hourMode,boolean stacked){
   int hour=time.getHour(),minute=time.getMinute();boolean twelve=hourMode==1;
   String h=twelve?Integer.toString(hour%12==0?12:hour%12):String.format(Locale.ROOT,"%02d",hour);
   String m=String.format(Locale.ROOT,"%02d",minute);
   String suffix=twelve?" "+marker(script,hour>=12):"";
   return digits(h+(stacked?"\n":":")+m+suffix,script);
 }
 static String marker(int script,boolean pm){return switch(script){case 1->pm?"ب.ظ":"ق.ظ";case 2->pm?"م":"ص";default->pm?"pm":"am";};}
 static String digits(String text,int script){int base=script==1?0x6f0:script==2?0x660:48;StringBuilder out=new StringBuilder();for(char ch:text.toCharArray())out.append(ch>='0'&&ch<='9'?(char)(base+ch-'0'):ch);return out.toString();}
 static boolean needsIndependentClock(WidgetStyle style){return style.digits!=0||style.hourMode==1;}
 static long nextMinute(long now){return now-now%60000L+60000L+100L;}
}
