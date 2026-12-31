package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
import java.time.*;
public class CalendarPresentationTest {
 @Test public void knownDates(){
   LocalDate day=LocalDate.of(2026,12,31);
   assertEquals("پنجشنبه",CalendarPresentation.weekday(day));
   assertEquals("۳۱ دسامبر ۲۰۲۶",CalendarPresentation.gregorian(day));
   assertEquals("۱۰ دی ۱۴۰۵",LocalCalendar.fromGregorian(day).label());
   assertTrue(CalendarPresentation.hijri(day).contains("۱۴۴۸"));
 }
 @Test public void responsiveHeaderAndSevenColumns(){
   assertTrue(CalendarPresentation.compactHeader(320,1f));
   assertFalse(CalendarPresentation.compactHeader(393,1f));
   assertTrue(CalendarPresentation.compactHeader(393,1.5f));
   for(int width:new int[]{320,393,568})for(float scale:new float[]{1f,1.3f,1.5f,2f}){
      int diameter=CalendarPresentation.cellDiameter(width,scale);
      assertTrue(7*diameter+64<=width);
      assertTrue(diameter>=30);
   }
 }
 @Test public void labelsAcrossAllowedRange(){
   for(int year=1300;year<=1500;year++)for(int month=1;month<=12;month++){
      LocalDate day=LocalCalendar.toGregorian(year,month,1);
      assertFalse(CalendarPresentation.hijri(day).isEmpty());
      assertFalse(CalendarPresentation.gregorian(day).isEmpty());
      assertFalse(CalendarPresentation.weekday(day).isEmpty());
   }
 }
}
