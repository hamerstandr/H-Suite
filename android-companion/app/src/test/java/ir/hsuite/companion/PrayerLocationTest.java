package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.time.*;
import java.util.*;

public class PrayerLocationTest {
 @Test public void cityLocalZoneAndDst(){
   PrayerTimes.City london=new PrayerTimes.City("London",51.5072,-0.1276,ZoneId.of("Europe/London"));
   LocalDate summer=LocalDate.of(2026,7,1),winter=LocalDate.of(2026,1,1);
   for(LocalDate day:List.of(summer,winter)){
    Instant noon=PrayerTimes.calculate(day,london,PrayerTimes.Method.TEHRAN).get(PrayerTimes.Prayer.DHUHR);assertNotNull(noon);assertEquals(day,noon.atZone(london.zone).toLocalDate());
    assertEquals(day.equals(summer)?3600:0,noon.atZone(london.zone).getOffset().getTotalSeconds());
    assertTrue(PrayerTimes.next(noon.minusSeconds(60),london,PrayerTimes.Method.TEHRAN,EnumSet.of(PrayerTimes.Prayer.DHUHR)).orElseThrow().instant.equals(noon));
   }
   assertEquals("۰۱:۰۰",PrayerTimes.time(Instant.parse("2026-07-01T00:00:00Z"),london.zone));
 }
 @Test public void dateLineAndPolarNight(){
   PrayerTimes.City auckland=new PrayerTimes.City("Auckland",-36.85,174.76,ZoneId.of("Pacific/Auckland"));
   LocalDate day=LocalDate.of(2026,12,31);Instant noon=PrayerTimes.calculate(day,auckland,PrayerTimes.Method.JAFARI).get(PrayerTimes.Prayer.DHUHR);assertEquals(day,noon.atZone(auckland.zone).toLocalDate());
   PrayerTimes.City tromsø=new PrayerTimes.City("Tromso",69.65,18.96,ZoneId.of("Europe/Oslo"));
   assertNull(PrayerTimes.calculate(LocalDate.of(2026,6,21),tromsø,PrayerTimes.Method.JAFARI).get(PrayerTimes.Prayer.FAJR));
   assertTrue(PrayerTimes.calculate(day,90,0,PrayerTimes.Method.JAFARI,ZoneOffset.UTC).isEmpty());
 }
 @Test public void noSilentLocationOrStaleFix(){
   long now=2*PrayerLocationPolicy.MAX_AGE_MS,stamp=now-20;PrayerTimes.City fixed=PrayerTimes.CITIES[0],travel=new PrayerTimes.City("موقعیت فعلی",1,2,ZoneOffset.UTC);
   assertSame(fixed,PrayerLocationPolicy.choose(fixed,travel,false,true,stamp,now));assertSame(fixed,PrayerLocationPolicy.choose(fixed,travel,true,false,stamp,now));assertSame(fixed,PrayerLocationPolicy.choose(fixed,travel,true,true,now-PrayerLocationPolicy.MAX_AGE_MS-1,now));assertSame(fixed,PrayerLocationPolicy.choose(fixed,travel,true,true,now+1,now));assertSame(travel,PrayerLocationPolicy.choose(fixed,travel,true,true,stamp,now));assertFalse(PrayerLocationPolicy.validCoordinates(Double.NaN,0));
 }
 @Test public void twoTabsAndNormalizedSearch()throws Exception{
   String input="1\tقم\tQom\t34.64\t50.88\tAsia/Tehran\tIR\n2\tلندن\tLondon\t51.5\t-0.1\tEurope/London\tGB\n3\tكيل\tKiel\t54.3\t10.1\tEurope/Berlin\tDE\n4\tInvalid\tInvalid\t0\t0\tBAD/ZONE\tGB\n";
   List<PrayerPlaces.Place> places=PrayerPlaces.read(new ByteArrayInputStream(input.getBytes(StandardCharsets.UTF_8)));assertEquals(3,places.size());assertEquals("قم",PrayerPlaces.find(places,true,"qom",100).get(0).city.name);assertTrue(PrayerPlaces.find(places,true,"London",100).isEmpty());assertEquals("لندن",PrayerPlaces.find(places,false,"London",100).get(0).city.name);assertEquals("Kiel",PrayerPlaces.find(places,false,"کیل",100).get(0).ascii);assertEquals(1,PrayerPlaces.find(places,false,"",1).size());
 }
 @Test public void shippedCatalogAndCivilDates()throws Exception{
   java.nio.file.Path path=java.nio.file.Path.of("src/main/assets/prayer_places.tsv");if(!java.nio.file.Files.isRegularFile(path))path=java.nio.file.Path.of("app/src/main/assets/prayer_places.tsv");
   List<PrayerPlaces.Place> entries=PrayerPlaces.read(java.nio.file.Files.newInputStream(path));assertEquals(6003,entries.size());assertEquals(431,entries.stream().filter(p->p.country.equals("IR")).count());
   assertEquals(244,entries.stream().map(p->p.country).distinct().count());assertFalse(PrayerPlaces.find(entries,true,"قم",100).isEmpty());assertFalse(PrayerPlaces.find(entries,false,"London",100).isEmpty());
   for(PrayerPlaces.Place place:entries)for(LocalDate date:List.of(LocalDate.of(2026,1,1),LocalDate.of(2026,6,21),LocalDate.of(2026,12,31))){
    Map<PrayerTimes.Prayer,Instant> times=PrayerTimes.calculate(date,place.city,PrayerTimes.Method.JAFARI);
    Instant noon=times.get(PrayerTimes.Prayer.DHUHR);if(noon!=null)assertEquals(place.label()+" / "+date,date,noon.atZone(place.city.zone).toLocalDate());
   }
 }
}
