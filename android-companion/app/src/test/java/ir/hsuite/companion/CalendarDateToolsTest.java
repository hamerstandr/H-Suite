package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
import java.time.LocalDate;
import java.time.DateTimeException;
public class CalendarDateToolsTest {
 @Test public void persianAndArabicInput(){assertEquals(LocalDate.of(2026,3,21),CalendarDateTools.parse(CalendarDateTools.Kind.SOLAR,new String[]{"۱۴۰۵","۰۱","۱"}));assertEquals(LocalDate.of(2026,3,21),CalendarDateTools.parse(CalendarDateTools.Kind.GREGORIAN,new String[]{"٢٠٢٦","٣","٢١"}));}
 @Test public void roundTrips(){for(int n=0;n<3650;n+=17){LocalDate x=LocalDate.of(2020,1,1).plusDays(n);for(var k:CalendarDateTools.Kind.values()){int[] a=CalendarDateTools.parts(x,k);assertEquals(x,CalendarDateTools.parse(k,new String[]{""+a[0],""+a[1],""+a[2]}));}}}
 @Test public void rejectsInvalidDates(){for(String[] v:new String[][]{{"1404","12","30"},{"1405","13","1"},{"1405","1","0"},{"1405","1","32"},{"1499","1","x"},{"1199","1","1"},{"1501","1","1"},{"","1","1"}}){try{CalendarDateTools.parse(CalendarDateTools.Kind.SOLAR,v);fail(java.util.Arrays.toString(v));}catch(DateTimeException|IllegalArgumentException expected){}}try{CalendarDateTools.parse(CalendarDateTools.Kind.GREGORIAN,new String[]{"2025","2","29"});fail();}catch(DateTimeException expected){}}
 @Test public void elapsedDays(){LocalDate today=LocalDate.of(2026,12,31);assertEquals(-1,CalendarDateTools.daysFromToday(today.minusDays(1),today));assertEquals(1,CalendarDateTools.daysFromToday(today.plusDays(1),today));assertEquals(0,CalendarDateTools.daysFromToday(today,today));}
}