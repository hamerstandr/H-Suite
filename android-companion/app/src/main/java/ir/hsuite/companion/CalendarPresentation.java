package ir.hsuite.companion;

import java.time.LocalDate;
import java.time.DateTimeException;
import java.time.chrono.HijrahDate;
import java.time.temporal.ChronoField;

/** Read-only presentation labels, independent of network and device locale. */
final class CalendarPresentation {
 private static final String[] WEEK={"دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه","یکشنبه"};
 private static final String[] HIJRI={"محرم","صفر","ربیع‌الاول","ربیع‌الثانی","جمادی‌الاول","جمادی‌الثانی","رجب","شعبان","رمضان","شوال","ذی‌القعده","ذی‌الحجه"};
 private static final String[] GREG={"ژانویه","فوریه","مارس","آوریل","مه","ژوئن","ژوئیه","اوت","سپتامبر","اکتبر","نوامبر","دسامبر"};
 private CalendarPresentation(){}
 static boolean compactHeader(int width,float fontScale){return width<=0||width<360||fontScale>=1.25f;}
 static int cellDiameter(int screenWidth,float fontScale){
   int width=screenWidth>0?screenWidth:320;
   return Math.max(20,Math.min(Math.round(30*Math.max(1,fontScale)),(width-64)/7));
 }
 static String weekday(LocalDate day){return WEEK[day.getDayOfWeek().getValue()-1];}
 static String gregorian(LocalDate day){return LocalCalendar.fa(day.getDayOfMonth())+" "+GREG[day.getMonthValue()-1]+" "+LocalCalendar.fa(day.getYear());}
 static String hijri(LocalDate day){
   try{
     HijrahDate h=HijrahDate.from(day);
     return LocalCalendar.fa(h.get(ChronoField.DAY_OF_MONTH))+" "+HIJRI[h.get(ChronoField.MONTH_OF_YEAR)-1]+" "+LocalCalendar.fa(h.get(ChronoField.YEAR));
   }catch(DateTimeException|IndexOutOfBoundsException ex){return "تاریخ قمری در دسترس نیست";}
 }
}
