package ir.hsuite.companion;
import java.time.*;
import java.util.*;

/** Local approximate solar times; angles reflect documented calculation conventions, not an official timetable. */
public final class PrayerTimes {
 private PrayerTimes(){}
 public enum Method { TEHRAN(17.7,4.5,14,"روش تهران"), JAFARI(16,4,14,"روش جعفری قم");
   final double dawn,nightfall,isha; public final String label; Method(double d,double m,double i,String l){dawn=d;nightfall=m;isha=i;label=l;} }
 public enum Prayer { FAJR("اذان صبح"), SUNRISE("طلوع آفتاب"), DHUHR("اذان ظهر"), ASR("وقت عصر"), SUNSET("غروب آفتاب"), MAGHRIB("اذان مغرب"), ISHA("وقت عشا"), MIDNIGHT("نیمه‌شب شرعی");
   public final String label; Prayer(String l){label=l;}public boolean alarmable(){return true;} public boolean audioPrayer(){return this!=SUNRISE&&this!=SUNSET&&this!=MIDNIGHT;} public String shortLabel(){return switch(this){case FAJR->"صبح";case SUNRISE->"طلوع";case DHUHR->"ظهر";case SUNSET->"غروب";case MAGHRIB->"مغرب";case MIDNIGHT->"نیمه‌شب";default->label;};}}
 public static final class City {public final String name;public final double latitude,longitude;public final ZoneId zone;City(String n,double a,double o){this(n,a,o,LocalCalendar.IRAN);}City(String n,double a,double o,ZoneId z){if(n==null||n.trim().isEmpty()||!PrayerLocationPolicy.validCoordinates(a,o)||z==null)throw new IllegalArgumentException("City");name=n;latitude=a;longitude=o;zone=z;}}
 public static final City[] CITIES={new City("قم",34.64,50.88),new City("تهران",35.69,51.39),new City("مشهد",36.30,59.60),new City("اصفهان",32.65,51.67),new City("شیراز",29.59,52.58),new City("تبریز",38.08,46.29),new City("اهواز",31.32,48.67),new City("رشت",37.28,49.58),new City("کرج",35.84,50.94),new City("یزد",31.90,54.36),new City("کرمان",30.28,57.08),new City("همدان",34.80,48.52),new City("بندرعباس",27.18,56.27),new City("زاهدان",29.50,60.86),new City("اردبیل",38.25,48.30),new City("ارومیه",37.55,45.08),new City("کرمانشاه",34.31,47.07),new City("بوشهر",28.97,50.84)};
 public static final Prayer[] DISPLAY={Prayer.FAJR,Prayer.SUNRISE,Prayer.DHUHR,Prayer.SUNSET,Prayer.MAGHRIB,Prayer.MIDNIGHT};
 private static double rad(double a){return Math.toRadians(a);}
 private static double minutes(double latitude,double decl,double altitude){
   double c=(Math.sin(rad(altitude))-Math.sin(rad(latitude))*Math.sin(decl))/(Math.cos(rad(latitude))*Math.cos(decl));
   return c < -1||c>1?Double.NaN:Math.toDegrees(Math.acos(c))*4;
 }
 // NOAA fractional year, equation of time and declination.
 private static EnumMap<Prayer,Instant> calculateSolar(LocalDate day,double latitude,double longitude,Method method,ZoneId zone){
   if(!PrayerLocationPolicy.validCoordinates(latitude,longitude))throw new IllegalArgumentException("Coordinates");
   if(Math.abs(latitude)>=89.9)return new EnumMap<>(Prayer.class);
   double gamma=2*Math.PI/day.lengthOfYear()*(day.getDayOfYear()-1);
   double eq=229.18*(.000075+.001868*Math.cos(gamma)-.032077*Math.sin(gamma)-.014615*Math.cos(2*gamma)-.040849*Math.sin(2*gamma));
   double decl=.006918-.399912*Math.cos(gamma)+.070257*Math.sin(gamma)-.006758*Math.cos(2*gamma)+.000907*Math.sin(2*gamma)-.002697*Math.cos(3*gamma)+.00148*Math.sin(3*gamma);
   double noon=720-4*longitude-eq;
   double rise=minutes(latitude,decl,-.833),dawn=minutes(latitude,decl,-method.dawn),maghrib=minutes(latitude,decl,-method.nightfall),isha=minutes(latitude,decl,-method.isha);
   double asrAltitude=Math.toDegrees(Math.atan(1/(1+Math.tan(Math.abs(rad(latitude)-decl)))));
   double[] offsets={noon-dawn,noon-rise,noon,noon+minutes(latitude,decl,asrAltitude),noon+rise,noon+maghrib,noon+isha};
   EnumMap<Prayer,Instant> result=new EnumMap<>(Prayer.class);
   for(Prayer p:Prayer.values())if(p.ordinal()<offsets.length&&Double.isFinite(offsets[p.ordinal()])){
     Instant instant=day.atStartOfDay(ZoneOffset.UTC).toInstant().plusSeconds(Math.round(offsets[p.ordinal()]*60/60)*60);
     // For cities near a date boundary, preserve the selected local civil day.
     LocalDate civil=instant.atZone(zone).toLocalDate();
     if(civil.isBefore(day))instant=instant.plus(Duration.ofDays(1));else if(civil.isAfter(day))instant=instant.minus(Duration.ofDays(1));
     result.put(p,instant);
   }
   return result;
 }
 /** Shia legal midnight estimate: halfway from today's sunset to tomorrow's dawn. */
 public static EnumMap<Prayer,Instant> calculate(LocalDate day,double latitude,double longitude,Method method,ZoneId zone){
   EnumMap<Prayer,Instant> values=calculateSolar(day,latitude,longitude,method,zone);
   Instant sunset=values.get(Prayer.SUNSET);
   Instant dawn=calculateSolar(day.plusDays(1),latitude,longitude,method,zone).get(Prayer.FAJR);
   if(sunset!=null&&dawn!=null&&dawn.isAfter(sunset))values.put(Prayer.MIDNIGHT,sunset.plusSeconds(Duration.between(sunset,dawn).getSeconds()/2));
   return values;
 }
 public static EnumMap<Prayer,Instant> calculate(LocalDate day,City c,Method m){return calculate(day,c.latitude,c.longitude,m,c.zone);}
 public static final class Next { public final Prayer prayer;public final Instant instant;Next(Prayer p,Instant i){prayer=p;instant=i;} }
 public static Optional<Next> next(Instant now,City city,Method m,Set<Prayer> enabled){
   LocalDate day=now.atZone(city.zone).toLocalDate();Next next=null;
   for(int d=-1;d<=1;d++)for(var e:calculate(day.plusDays(d),city,m).entrySet())if(e.getKey().alarmable()&&enabled.contains(e.getKey())&&e.getValue().isAfter(now)&&(next==null||e.getValue().isBefore(next.instant)))next=new Next(e.getKey(),e.getValue());
   return Optional.ofNullable(next);
 }
 public static Optional<Next> nextDisplay(Instant now,City city,Method method){
   return next(now,city,method,EnumSet.copyOf(Arrays.asList(DISPLAY)));
 }
 public static String time(Instant instant){return time(instant,LocalCalendar.IRAN);}
 public static String time(Instant instant,ZoneId zone){return instant==null?"—":LocalCalendar.fa(instant.atZone(zone).format(java.time.format.DateTimeFormatter.ofPattern("HH:mm")));}
}
