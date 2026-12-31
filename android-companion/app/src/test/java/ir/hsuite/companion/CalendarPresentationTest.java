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
 @Test public void labelsAcrossAllowedRange(){
   for(int year=1300;year<=1500;year++)for(int month=1;month<=12;month++){
      LocalDate day=LocalCalendar.toGregorian(year,month,1);
      assertFalse(CalendarPresentation.hijri(day).isEmpty());
      assertFalse(CalendarPresentation.gregorian(day).isEmpty());
      assertFalse(CalendarPresentation.weekday(day).isEmpty());
   }
 }
}
