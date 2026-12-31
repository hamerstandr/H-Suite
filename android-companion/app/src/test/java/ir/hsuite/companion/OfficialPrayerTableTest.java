package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
import java.net.URI;
import java.time.*;
import java.util.*;

public class OfficialPrayerTableTest {
 private static final PrayerTimes.City QOM=PrayerTimes.CITIES[0],TEHRAN=PrayerTimes.CITIES[1];
 private static final LocalDate TODAY=LocalCalendar.toGregorian(1405,10,10);
 // Two factual public rows transcribed from the Calendar Center's Qom/Tehran 1405 PDF page Dey.
 // Other rows are generated local fixture-only, not claimed official.
 private static final String QOM_ROW="23:25 17:26 17:06 12:09 7:13 5:45 پنجشنبه 10";
 private static final String TEHRAN_ROW="23:22 17:21 17:01 12:07 7:14 5:44 پنجشنبه 10";
 private static List<String> rows(PrayerTimes.City city,int month,String today){
   List<String> result=new ArrayList<>();for(int day=1;day<=LocalCalendar.days(1405,month);day++){
     if(month==10&&day==10){result.add(today);continue;}
     Map<PrayerTimes.Prayer,Instant> times=PrayerTimes.calculate(LocalCalendar.toGregorian(1405,month,day),city,PrayerTimes.Method.TEHRAN);
     StringJoiner line=new StringJoiner(" ");
     for(int i=5;i>=0;i--)line.add(times.get(OfficialPrayerTable.KINDS[i]).atZone(city.zone).toLocalTime().format(java.time.format.DateTimeFormatter.ofPattern("HH:mm")));
     line.add("شنبه").add(Integer.toString(day));result.add(line.toString());
   }return result;
 }
 @Test public void twoPublishedRowsMatchExactly(){
   Map<Integer,int[]> q=OfficialPrayerTable.month(rows(QOM,10,QOM_ROW),1405,10,QOM);
   Map<Integer,int[]> t=OfficialPrayerTable.month(rows(TEHRAN,10,TEHRAN_ROW),1405,10,TEHRAN);
   assertArrayEquals(new int[]{345,433,729,1026,1046,1405},q.get(10));
   assertArrayEquals(new int[]{344,434,727,1021,1041,1402},t.get(10));
   EnumMap<PrayerTimes.Prayer,Instant> mixed=PrayerTimes.calculate(TODAY,QOM,PrayerTimes.Method.JAFARI);
   Instant originalAsr=mixed.get(PrayerTimes.Prayer.ASR),originalIsha=mixed.get(PrayerTimes.Prayer.ISHA);
   OfficialPrayerTable.apply(mixed,TODAY,QOM,q.get(10));
   assertEquals(LocalTime.of(5,45),mixed.get(PrayerTimes.Prayer.FAJR).atZone(QOM.zone).toLocalTime());
   assertEquals(LocalTime.of(17,26),mixed.get(PrayerTimes.Prayer.MAGHRIB).atZone(QOM.zone).toLocalTime());
   assertEquals(originalAsr,mixed.get(PrayerTimes.Prayer.ASR));assertEquals(originalIsha,mixed.get(PrayerTimes.Prayer.ISHA));
 }
 @Test public void rejectsMissingConflictingAndShiftedRows(){
   List<String> incomplete=rows(QOM,10,QOM_ROW);incomplete.remove(9);
   assertThrows(IllegalArgumentException.class,()->OfficialPrayerTable.month(incomplete,1405,10,QOM));
   List<String> conflict=rows(QOM,10,QOM_ROW);conflict.add(QOM_ROW.replace("5:45","5:46"));
   assertThrows(IllegalArgumentException.class,()->OfficialPrayerTable.month(conflict,1405,10,QOM));
   List<String> invalid=rows(QOM,10,QOM_ROW.replace("7:13","8:13"));
   assertThrows(IllegalArgumentException.class,()->OfficialPrayerTable.month(invalid,1405,10,QOM));
 }
 @Test public void coordinatesAndPersianDigits(){
   List<OfficialPrayerTable.TextCell> cells=new ArrayList<>();
   String[] fields={"۲۳:۲۵","۱۷:۲۶","۱۷:۰۶","۱۲:۰۹","۷:۱۳","۵:۴۵","پنجشنبه","۱۰"};
   for(int i=fields.length-1;i>=0;i--)cells.add(new OfficialPrayerTable.TextCell(40*i,50f+(i%2),fields[i]));
   List<String> lines=rows(QOM,10,QOM_ROW);lines.set(9,OfficialPrayerTable.coordinateLines(cells).get(0));
   assertArrayEquals(new int[]{345,433,729,1026,1046,1405},OfficialPrayerTable.month(lines,1405,10,QOM).get(10));
   lines.set(9,"۱۰ پنجشنبه ۵:۴۵ ۷:۱۳ ۱۲:۰۹ ۱۷:۰۶ ۱۷:۲۶ ۲۳:۲۵");
   assertArrayEquals(new int[]{345,433,729,1026,1046,1405},OfficialPrayerTable.month(lines,1405,10,QOM).get(10));
 }
 @Test public void sourceOnlyFromExactHostCityAndYear(){
   OfficialPrayerTable.CitySource q=OfficialPrayerTable.city(QOM,false),t=OfficialPrayerTable.city(TEHRAN,false);
   URI good=q.pinned(1405);
   assertTrue(OfficialPrayerTable.validPdf(good,q,1405));
   assertFalse(OfficialPrayerTable.validPdf(good,t,1405));
   assertFalse(OfficialPrayerTable.validPdf(good,q,1406));
   assertNull(OfficialPrayerTable.city(QOM,true));
   assertNull(OfficialPrayerTable.city(new PrayerTimes.City("قم",34.64,50.88,ZoneId.of("UTC")),false));
   assertNull(OfficialPrayerTable.city(new PrayerTimes.City("کاشان",33.98,51.43),false));
   assertFalse(OfficialPrayerTable.officialHost(URI.create("https://calendar.ut.ac.ir.example.com/")));
   assertFalse(OfficialPrayerTable.officialHost(URI.create("http://calendar.ut.ac.ir/")));
   assertFalse(OfficialPrayerTable.officialHost(URI.create("https://fake@calendar.ut.ac.ir/")));
   assertNull(OfficialPrayerTable.yearLink("<a href='https://example.org/'>اوقات شرعی مراکز استان ها ۱۴۰۶</a>",1406));
   URI annual=OfficialPrayerTable.yearLink("<a href='/"+OfficialPrayerTable.indexUri().getRawPath().substring(1)+"/-/asset_publisher/fake/content/fixture'>اوقات شرعی مراکز استان ها ۱۴۰۶</a>",1406);
   assertNotNull(annual);
   String future="https://calendar.ut.ac.ir/documents/123/456/Qom1406.pdf/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa?t=1";
   assertEquals(URI.create(future),OfficialPrayerTable.cityLink("<a href='"+future+"'>قم</a>",annual,q,1406));
   assertNull(OfficialPrayerTable.cityLink("<a href='"+future+"'>تهران</a>",annual,q,1406));
 }
 @Test public void headerRequiresExactCityYearMonth(){
   OfficialPrayerTable.CitySource q=OfficialPrayerTable.city(QOM,false);
   assertTrue(OfficialPrayerTable.header("۱۴۰۵ سال دي در قم شرعي اوقات",1405,10,q));
   assertFalse(OfficialPrayerTable.header("۱۴۰۵ سال آذر در قم شرعي اوقات",1405,10,q));
   assertFalse(OfficialPrayerTable.header("۱۴۰۵ سال اردیبهشت در قم شرعي اوقات",1405,10,q));
   assertFalse(OfficialPrayerTable.header("۱۴۰۴ سال دي در قم شرعي اوقات",1405,10,q));
   assertFalse(OfficialPrayerTable.header("۱۴۰۵ سال دي در تهران شرعي اوقات",1405,10,q));
 }
 @Test public void refreshPolicyOptInNetworkWorkerAndBackoff(){
   assertFalse(OfficialPrayerTable.eligible(false,36,true));assertFalse(OfficialPrayerTable.eligible(true,34,true));assertFalse(OfficialPrayerTable.eligible(true,36,false));assertTrue(OfficialPrayerTable.eligible(true,35,true));
   assertTrue(OfficialPrayerTable.due(false,1000,900,500));assertFalse(OfficialPrayerTable.due(true,1000,900,500));assertTrue(OfficialPrayerTable.due(true,1000,500,500));assertTrue(OfficialPrayerTable.due(true,500,1000,500));
   assertEquals(400,OfficialPrayerTable.retryDelay(1000,900,500));assertEquals(0,OfficialPrayerTable.retryDelay(1000,500,500));assertEquals(0,OfficialPrayerTable.retryDelay(500,1000,500));
 }
 @Test public void yearlyCacheRequiresEveryDateAndPreservesOfficialValues(){
   List<int[]> data=new ArrayList<>();
   for(int m=1;m<=12;m++)data.addAll(OfficialPrayerTable.month(rows(QOM,m,QOM_ROW),1405,m,QOM).values());
   assertEquals(365,data.size());String encoded=OfficialPrayerTable.encode(data);
   List<int[]> cached=OfficialPrayerTable.decode(encoded,1405,QOM);
   assertEquals(365,cached.size());assertArrayEquals(new int[]{345,433,729,1026,1046,1405},cached.get((int)(TODAY.toEpochDay()-LocalCalendar.yearStart(1405).toEpochDay())));
   assertTrue(OfficialPrayerTable.decode(encoded.substring(encoded.indexOf(';')+1),1405,QOM).isEmpty());
   assertTrue(OfficialPrayerTable.decode(encoded.replaceFirst("[0-9]+","99999"),1405,QOM).isEmpty());
 }
}
