package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
import java.time.*;
import java.util.*;

public class LocalCalendarTest {
 @Test public void officialEpochAndLeap(){
   assertEquals(LocalDate.of(2024,3,20),LocalCalendar.yearStart(1403));
   assertEquals(LocalDate.of(2025,3,21),LocalCalendar.yearStart(1404));
   assertEquals(LocalDate.of(2026,3,21),LocalCalendar.yearStart(1405));
   assertEquals(LocalDate.of(2027,3,21),LocalCalendar.yearStart(1406));
   assertEquals(30,LocalCalendar.days(1403,12));assertEquals(29,LocalCalendar.days(1404,12));
   for(int y=1395;y<1411;y++)for(int m=1;m<=12;m++)for(int d=1;d<=LocalCalendar.days(y,m);d++){
     LocalCalendar.Date parsed=LocalCalendar.fromGregorian(LocalCalendar.toGregorian(y,m,d));assertEquals(y,parsed.year);assertEquals(m,parsed.month);assertEquals(d,parsed.day);
   }
 }
 @Test public void solarTimesAndNext(){
   var d=LocalDate.of(2026,12,30);var tehran=PrayerTimes.calculate(d,PrayerTimes.CITIES[1],PrayerTimes.Method.TEHRAN);
   assertEquals(8,tehran.size());Instant previous=null;for(PrayerTimes.Prayer p:PrayerTimes.Prayer.values()){var t=tehran.get(p);if(previous!=null)assertTrue(t.isAfter(previous));previous=t;}
   // Independently published Tehran timetable Dec 30: 05:44, 07:14, 12:07, 17:20.
   // Approximate NOAA calculation allowed 12-minute tolerance; not certified official.
   int[] independent={5*60+44,7*60+14,12*60+7,17*60+20};
   PrayerTimes.Prayer[] p={PrayerTimes.Prayer.FAJR,PrayerTimes.Prayer.SUNRISE,PrayerTimes.Prayer.DHUHR,PrayerTimes.Prayer.MAGHRIB};
   for(int i=0;i<p.length;i++){var z=tehran.get(p[i]).atZone(LocalCalendar.IRAN);assertTrue(Math.abs(z.getHour()*60+z.getMinute()-independent[i])<=12);}
   var qom=PrayerTimes.calculate(d,PrayerTimes.CITIES[0],PrayerTimes.Method.JAFARI);
   assertEquals(8,qom.size());assertTrue(qom.get(PrayerTimes.Prayer.MAGHRIB).isAfter(qom.get(PrayerTimes.Prayer.SUNSET)));
   Instant now=qom.get(PrayerTimes.Prayer.ISHA).plusSeconds(60);
   var next=PrayerTimes.next(now,PrayerTimes.CITIES[0],PrayerTimes.Method.JAFARI,EnumSet.of(PrayerTimes.Prayer.FAJR)).orElseThrow();
   assertEquals(PrayerTimes.Prayer.FAJR,next.prayer);assertEquals(d.plusDays(1),next.instant.atZone(LocalCalendar.IRAN).toLocalDate());
   assertTrue(PrayerTimes.next(now,PrayerTimes.CITIES[0],PrayerTimes.Method.JAFARI,EnumSet.noneOf(PrayerTimes.Prayer.class)).isEmpty());
 }
 @Test public void midnightAndReminderLabels(){
   LocalDate day=LocalDate.of(2026,12,30);
   var city=PrayerTimes.CITIES[0];var method=PrayerTimes.Method.JAFARI;
   var today=PrayerTimes.calculate(day,city,method);
   Instant sunset=today.get(PrayerTimes.Prayer.SUNSET), dawn=PrayerTimes.calculate(day.plusDays(1),city,method).get(PrayerTimes.Prayer.FAJR);
   assertEquals(sunset.plusSeconds(Duration.between(sunset,dawn).getSeconds()/2),today.get(PrayerTimes.Prayer.MIDNIGHT));
   assertFalse(PrayerTimes.Prayer.SUNSET.audioPrayer());assertFalse(PrayerTimes.Prayer.SUNRISE.audioPrayer());assertFalse(PrayerTimes.Prayer.MIDNIGHT.audioPrayer());
   assertTrue(PrayerTimes.Prayer.MIDNIGHT.alarmable());
   assertEquals(PrayerTimes.Prayer.SUNRISE,PrayerTimes.nextDisplay(today.get(PrayerTimes.Prayer.FAJR),city,method).orElseThrow().prayer);
 }
 @Test public void lateAlarmRejected(){
   long due=1000000000L;assertTrue(PrayerAlarm.timely(due,due));assertTrue(PrayerAlarm.timely(due,due+60_000));assertFalse(PrayerAlarm.timely(due,due-60_000));assertFalse(PrayerAlarm.timely(due,due+16*60_000));assertFalse(PrayerAlarm.timely(0,due));
 }
}
