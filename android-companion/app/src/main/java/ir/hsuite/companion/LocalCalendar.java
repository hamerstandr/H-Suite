package ir.hsuite.companion;
import java.time.*;
import java.util.*;

/** Solar Hijri conversion using Borkowski year-boundary rules, not a network calendar. */
public final class LocalCalendar {
 private LocalCalendar(){}
 public static final String[] MONTHS={"فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"};
 public static final ZoneId IRAN=ZoneId.of("Asia/Tehran");
 private static final int[] BREAKS={-61,9,38,199,426,686,756,818,1111,1181,1210,1635,2060,2097,2192,2262,2324,2394,2456,3178};
 public static final class Date {
   public final int year,month,day;
   public Date(int y,int m,int d){year=y;month=m;day=d;}
   public String label(){return fa(day)+" "+MONTHS[month-1]+" "+fa(year);}
 }
 // The number of Jalali/Gregorian leap years up to the spring equinox.
 public static LocalDate yearStart(int y){
   if(y<1200||y>1601)throw new IllegalArgumentException("Year");
   int g=y+621, jLeaps=-14, previous=BREAKS[0],jump=0;
   for(int i=1;i<BREAKS.length;i++){int next=BREAKS[i];jump=next-previous;if(y<next)break;jLeaps+=(jump/33)*8+(jump%33)/4;previous=next;}
   int n=y-previous;jLeaps+=(n/33)*8+((n%33)+3)/4;
   if(jump%33==4&&jump-n==4)jLeaps++;
   int gregLeaps=g/4-((g/100+1)*3)/4-150;
   return LocalDate.of(g,3,20+jLeaps-gregLeaps);
 }
 public static int days(int y,int m){if(m<1||m>12)throw new IllegalArgumentException("Month");if(m<=6)return 31;if(m<12)return 30;return (int)(yearStart(y+1).toEpochDay()-yearStart(y).toEpochDay())-336;}
 public static LocalDate toGregorian(int y,int m,int d){if(d<1||d>days(y,m))throw new IllegalArgumentException("Day");int start=m<=6?(m-1)*31:186+(m-7)*30;return yearStart(y).plusDays(start+d-1);}
 public static Date fromGregorian(LocalDate d){
   int y=d.getYear()-621;if(d.isBefore(yearStart(y)))y--;long n=d.toEpochDay()-yearStart(y).toEpochDay();
   int m=n<186?(int)n/31+1:(int)(n-186)/30+7;
   return new Date(y,m,(int)(n-(m<=6?(m-1)*31:186+(m-7)*30))+1);
 }
 public static LocalDate today(){return LocalDate.now(IRAN);}
 public static String fa(Object value){return value.toString().replace('0','۰').replace('1','۱').replace('2','۲').replace('3','۳').replace('4','۴').replace('5','۵').replace('6','۶').replace('7','۷').replace('8','۸').replace('9','۹');}
}
