package ir.hsuite.companion;

import java.time.*;
import java.time.chrono.HijrahDate;
import java.time.temporal.ChronoField;
import java.time.temporal.ChronoUnit;

/** Offline converter. Lunar dates are computed Hijrah dates, not an official moon-sighting table. */
final class CalendarDateTools {
 enum Kind { SOLAR, GREGORIAN, LUNAR }
 private CalendarDateTools(){}
 private static final LocalDate MIN=LocalCalendar.toGregorian(1300,1,1);
 private static final LocalDate MAX=LocalCalendar.toGregorian(1500,12,LocalCalendar.days(1500,12));
 static int number(String value,int limit){
   if(value==null||value.isEmpty()||value.length()>limit)throw new IllegalArgumentException("number");
   int result=0;for(int i=0;i<value.length();i++){char c=value.charAt(i);int d=Character.digit(c,10);if(d<0)throw new IllegalArgumentException("digit");result=result*10+d;}return result;
 }
 static LocalDate parse(Kind kind,String[] fields){
   if(fields==null||fields.length!=3)throw new IllegalArgumentException("date");
   int y=number(fields[0],4),m=number(fields[1],2),d=number(fields[2],2);
   LocalDate date=switch(kind){case SOLAR->LocalCalendar.toGregorian(y,m,d);case GREGORIAN->LocalDate.of(y,m,d);case LUNAR->LocalDate.from(HijrahDate.of(y,m,d));};
   if(date.isBefore(MIN)||date.isAfter(MAX))throw new IllegalArgumentException("supported range");return date;
 }
 static int[] parts(LocalDate day,Kind kind){
   if(day.isBefore(MIN)||day.isAfter(MAX))throw new IllegalArgumentException("supported range");
   return switch(kind){case SOLAR->{LocalCalendar.Date d=LocalCalendar.fromGregorian(day);yield new int[]{d.year,d.month,d.day};}case GREGORIAN->new int[]{day.getYear(),day.getMonthValue(),day.getDayOfMonth()};case LUNAR->{HijrahDate d=HijrahDate.from(day);yield new int[]{d.get(ChronoField.YEAR),d.get(ChronoField.MONTH_OF_YEAR),d.get(ChronoField.DAY_OF_MONTH)};}};
 }
 static long daysFromToday(LocalDate date,LocalDate today){return ChronoUnit.DAYS.between(today,date);}
}