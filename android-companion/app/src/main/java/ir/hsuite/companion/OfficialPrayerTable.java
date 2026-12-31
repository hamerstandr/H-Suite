package ir.hsuite.companion;

import java.io.*;
import java.net.*;
import java.time.*;
import java.util.*;
import java.util.regex.*;
import java.nio.charset.StandardCharsets;

/** Uses only publicly linked University of Tehran provincial-capital tables. No coordinates are transmitted. */
final class OfficialPrayerTable {
 static final String HOST="calendar.ut.ac.ir";
 static final String INDEX="https://calendar.ut.ac.ir/اوقات-شرعي-مراکز-استانها";
 static final PrayerTimes.Prayer[] KINDS={PrayerTimes.Prayer.FAJR,PrayerTimes.Prayer.SUNRISE,PrayerTimes.Prayer.DHUHR,
    PrayerTimes.Prayer.SUNSET,PrayerTimes.Prayer.MAGHRIB,PrayerTimes.Prayer.MIDNIGHT};
 private static final Map<String,CitySource> SOURCES=new HashMap<>();
 static final class CitySource{
  final String city, stem, path1405;
  CitySource(String city,String path){this.city=city;path1405=path;stem=path.substring(path.lastIndexOf('/',path.indexOf("1405"))+1,path.indexOf("1405"));}
  String id(){return stem.toLowerCase(Locale.ROOT);}
  URI pinned(int year){return year==1405?URI.create("https://"+HOST+"/documents/"+path1405):null;}
 }
 static { 
  put("اراک","2139738/7098005/Arak1405.pdf/3bfe9402-7476-7982-0903-d6e7e64e0e5a?t=1771052764819");
  put("اردبیل","2139738/7098005/Ardebil1405.pdf/6e2c753e-9fb2-f0cc-0bc3-4a0423273449?t=1771052765168");
  put("ارومیه","2139738/7098005/Orumyeh1405.pdf/797bd23f-79bc-b9ff-cd4e-7f4cf7914d89?t=1771052759196");
  put("اصفهان","2139738/7098005/Isfahan1405.pdf/58eb35a1-928a-d23c-fb32-d9dc544dca8c?t=1771052768157");
  put("اهواز","2139738/7098005/Ahvaz1405.pdf/9c4f4f48-2317-e840-26f2-c2c1bf8dd36c?t=1771052764487");
  put("ایلام","2139738/7098005/Ilam1405.pdf/3e1e57cc-e0d0-99e2-5755-4859c4916985?t=1771052767778");
  put("بجنورد","2139738/7098005/Bojnord1405.pdf/5686f5e0-017d-a78e-9637-332fb286103a?t=1771052766267");
  put("بیرجند","2139738/7098005/Birjand1405.pdf/9b0add66-ef7d-83b3-7833-7aef5efa6499?t=1771052765953");
  put("بندرعباس","2139738/7098005/BandarAbbas1405.pdf/df5134b3-0b88-69de-674c-e00b29fd09f0?t=1771052765501");
  put("بوشهر","2139738/7098005/Boshehr1405.pdf/7255b0aa-4c05-c1a6-a0b8-5350ab519131?t=1771052766627");
  put("تبریز","2139738/7098005/Tabriz1405.pdf/2a80e6a6-a466-42c6-3b57-67e49ad4900f?t=1771052762295");
  put("تهران","2139738/7098005/Tehran1405.pdf/326ce4fc-cf06-a78d-9d40-e45af83612a4?t=1771052762738");
  put("خرم آباد","2139738/7098005/Khorramabad1405.pdf/f9b4462f-a2ef-0bf3-a1b7-38f0873dd4f0?t=1771052758554");
  put("رشت","2139738/7098005/Rasht1405.pdf/20041b72-9d04-d772-4fd0-b1e166cdf173?t=1771052760220");
  put("زاهدان","2139738/7098005/Zahedan1405.pdf/ec6e85ff-71e1-1fb5-8bdc-64b9f0344249?t=1771052763701");
  put("زنجان","2139738/7098005/Zanjan1405.pdf/47c7ac03-c935-eb99-fdbe-e90bd235e08b?t=1771052764084");
  put("ساری","2139738/7098005/Sari1405.pdf/f48e92f2-42ee-0656-f6b9-7649690ebe0e?t=1771052760983");
  put("سمنان","2139738/7098005/Semnan1405.pdf/af3f98dc-6156-6e04-7a88-9d9e8215b8df?t=1771052761300");
  put("سنندج","2139738/7098005/Sanandaj1405.pdf/a11b0a3b-dc4e-e1b9-ef0a-9e3a52e407ca?t=1771052760573");
  put("شهرکرد","2139738/7098005/Shahrkord1405.pdf/f11e993c-094e-7416-3768-9488850976f9?t=1771052761629");
  put("شیراز","2139738/7098005/Shiraz1405.pdf/c91a775e-dbac-ee88-a02a-73c28751fa3d?t=1771052761948");
  put("قزوین","2139738/7098005/Qazvin1405.pdf/9cd2c8be-b9b4-45fb-49b8-f24b7b9931dd?t=1771052759524");
  put("قم","2139738/7098005/Qom1405.pdf/9ae2c222-14ce-e341-c1cb-2fad8c5dac3b?t=1771052759857");
  put("کرج","2139738/7098005/Karaj1405.pdf/4f262e1f-0d6c-702e-8c27-b49cc41a3eb8?t=1771052757420");
  put("کرمان","2139738/7098005/Kerman1405pdf.pdf/cc3d3c87-c464-905a-4c49-e4608502a6fe?t=1771052757815");
  put("کرمانشاه","2139738/7098005/Kermanshah1405.pdf/36f65e74-75e4-382b-6bcf-522b592906c6?t=1771052758152");
  put("گرگان","2139738/7098005/Gorgan1405.pdf/44eb654a-e47a-f1bd-63d2-c13da2d981a4?t=1771052766950");
  put("مشهد","2139738/7098005/Mashhad1405.pdf/0a7ea80c-ad03-5496-a983-3d55bd66b911?t=1771052758861");
  put("همدان","2139738/7098005/Hamedan1405.pdf/d91eb9e9-5ee7-0478-8348-af3e772d9885?t=1771052767406");
  put("یاسوج","2139738/7098005/Yasooj1405.pdf/d14df8c6-3ae8-2035-41c4-ea1561f49f41?t=1771052763065");
  put("یزد","2139738/7098005/Yazd1405.pdf/2cd57c3a-918f-e6cd-9506-60887a9a7370?t=1771052763392");
 }
 private static void put(String city,String url){SOURCES.put(normalize(city),new CitySource(city,url));}
 static String normalize(String s){return java.text.Normalizer.normalize(s,java.text.Normalizer.Form.NFKC).replace('ي','ی').replace('ى','ی').replace('ك','ک').replaceAll("[\\s\\u200c\\u200f\\u200e\\u202a-\\u202e\\u2066-\\u2069]+","").toLowerCase(Locale.ROOT);}
 static CitySource city(PrayerTimes.City city,boolean travel){
   if(travel||!LocalCalendar.IRAN.equals(city.zone))return null;
   return SOURCES.get(normalize(city.name));
 }
 static boolean eligible(boolean enabled,int sdk,boolean supported){return enabled&&sdk>=35&&supported;}
 static boolean due(boolean cached,long now,long saved,long maxAge){return !cached||now<saved||now-saved>=maxAge;}
 static long retryDelay(long now,long last,long retry){return now>=last?Math.max(0,retry-(now-last)):0;}
 static boolean contains(PrayerTimes.Prayer kind){return Arrays.asList(KINDS).contains(kind);}
 static boolean officialHost(URI uri){return uri!=null&&"https".equals(uri.getScheme())&&HOST.equals(uri.getHost())
   &&uri.getRawUserInfo()==null&&(uri.getPort()==-1||uri.getPort()==443)&&uri.getRawFragment()==null
   &&uri.toASCIIString().length()<4096;}
 static boolean validPdf(URI uri,CitySource source,int year){
   if(!officialHost(uri))return false;
   String path=uri.getPath();
   return path!=null&&path.matches("/documents/[0-9]+/[0-9]+/"+Pattern.quote(source.stem)+year+"(?:pdf)?\\.pdf/[a-fA-F0-9-]{36}")
       &&(uri.getRawQuery()==null||uri.getRawQuery().matches("t=[0-9]{1,20}"));
 }
 private static final Pattern ANCHOR=Pattern.compile("(?is)<a\\b[^>]*?href\\s*=\\s*(['\"])(.*?)\\1[^>]*>(.*?)</a>");
 static String digits(String s){
  StringBuilder b=new StringBuilder(s.length());for(char c:s.toCharArray()){
   int d=Character.digit(c,10);b.append(d<0?c:(char)('0'+d));
  }return b.toString();
 }
 private static String unescape(String text){return text.replace("&amp;","&").replace("&#38;","&").replace("&#x26;","&").replace("&quot;","\"").replace("&#39;","'").replace("&nbsp;"," ");}
 private static String label(String inner){return normalize(digits(unescape(inner.replaceAll("<[^>]*>"," "))));}
 static URI indexUri(){return URI.create(INDEX);}
 private static URI link(URI from,String text){try{
  URI uri=from.resolve(unescape(text).trim());return officialHost(uri)?uri:null;
 }catch(RuntimeException bad){return null;}}
 static URI yearLink(String html,int year){
  Matcher a=ANCHOR.matcher(html);
  String title=normalize("اوقات شرعی مراکز استان");
  while(a.find()){
    String label=label(a.group(3));
    if(!label.contains(title)||!label.contains(Integer.toString(year)))continue;
    URI uri=link(indexUri(),a.group(2));if(uri==null)continue;
    String path=uri.getPath();
    if(path!=null&&path.startsWith(indexUri().getPath()+"/-/asset_publisher/"))return uri;
  }return null;
 }
 static URI cityLink(String html,URI from,CitySource city,int year){
  Matcher a=ANCHOR.matcher(html);
  while(a.find()){
   if(!label(a.group(3)).equals(normalize(city.city)))continue;
   URI uri=link(from,a.group(2));if(validPdf(uri,city,year))return uri;
  }return null;
 }

 static final class TextCell{
  final float x,y;final String text;TextCell(float x,float y,String text){this.x=x;this.y=y;this.text=text;}
 }
 /** Group cell-level PDF text by physical line, then order by x. Avoid OCR or guessing ambiguous times. */
 static List<String> coordinateLines(List<TextCell> input){
   ArrayList<TextCell> cells=new ArrayList<>(input);
   cells.sort(Comparator.comparingDouble(c->c.y));
   List<String> lines=new ArrayList<>();List<TextCell> row=new ArrayList<>();float y=Float.NaN;
   for(TextCell cell:cells){
    if(!Float.isFinite(cell.x)||!Float.isFinite(cell.y)||cell.text==null)continue;
    if(!row.isEmpty()&&Math.abs(y-cell.y)>3f){lines.add(join(row));row.clear();}
    if(row.isEmpty())y=cell.y;row.add(cell);
   }
   if(!row.isEmpty())lines.add(join(row));return lines;
 }
 private static String join(List<TextCell> cells){cells.sort(Comparator.comparingDouble(c->c.x));StringJoiner s=new StringJoiner(" ");for(TextCell c:cells)s.add(c.text);return s.toString();}
 private static final Pattern TIME=Pattern.compile("(?<![0-9:])([0-9]{1,2})\\s*:\\s*([0-9]{2})(?![0-9:])");
 private static final Pattern DAY=Pattern.compile("(?<![0-9])([0-9]{1,2})(?![0-9])");
 /** Published tables display Midnight/Maghrib/Sunset/Dhuhr/Sunrise/Fajr left to right; accept reverse
  * only if the record is independently plausible for its date and city. */
 static boolean header(String text,int year,int month,CitySource source){
   String normalized=java.text.Normalizer.normalize(digits(text),java.text.Normalizer.Form.NFKC)
      .replace('ي','ی').replace('ى','ی').replace('ك','ک').replaceAll("[\\p{M}\\u200c\\u200e\\u200f\\u202a-\\u202e\\u2066-\\u2069]","")
      .replaceAll("\\s+"," ");
   String city=source.city,name=LocalCalendar.MONTHS[month-1];
   return Pattern.compile("(?<![0-9])"+year+"(?![0-9])").matcher(normalized).find()
        && hasWord(normalized,city)&&hasWord(normalized,name);
 }
 private static boolean hasWord(String text,String value){
   for(String word:new String[]{value,value.replace(" ",""),new StringBuilder(value).reverse().toString(),new StringBuilder(value.replace(" ","")).reverse().toString()}){
     String pat="(?<!\\p{L})"+Pattern.quote(word)+"(?!\\p{L})";
     if(Pattern.compile(pat).matcher(text).find())return true;
   }return false;
 }
 static Map<Integer,int[]> month(List<String> lines,int year,int month,PrayerTimes.City city){
   int days=LocalCalendar.days(year,month);Map<Integer,int[]> result=new TreeMap<>();
   for(String line:lines){
    String clean=digits(line).replace('\u200e',' ').replace('\u200f',' ').replace('\u202a',' ').replace('\u202c',' ').replace('\u2066',' ').replace('\u2067',' ').replace('\u2069',' ');
    Matcher m=TIME.matcher(clean);ArrayList<Integer> times=new ArrayList<>();
    while(m.find()){
      int h=Integer.parseInt(m.group(1)),min=Integer.parseInt(m.group(2));if(h>23||min>59){times.clear();break;}times.add(h*60+min);
    }
    if(times.size()!=6)continue;
    Matcher d=DAY.matcher(TIME.matcher(clean).replaceAll(" "));if(!d.find())continue;
    int day=Integer.parseInt(d.group(1));if(d.find()||day<1||day>days)continue;
    int[] left=new int[6],right=new int[6];for(int i=0;i<6;i++){left[i]=times.get(5-i);right[i]=times.get(i);}
    LocalDate date=LocalCalendar.toGregorian(year,month,day);
    boolean l=plausible(left,date,city),r=plausible(right,date,city);
    if(l==r)throw new IllegalArgumentException("Ambiguous/unexpected official row");
    int[] value=l?left:right;
    if(result.containsKey(day)&&!Arrays.equals(result.get(day),value))throw new IllegalArgumentException("Conflicting day rows");
    result.put(day,value);
   }
   if(result.size()!=days)throw new IllegalArgumentException("Incomplete month");
   return result;
 }
 // Strong independent guard against off-by-column, corrupted, or wrong-month tables. Values remain the published minutes.
 static boolean plausible(int[] minutes,LocalDate date,PrayerTimes.City city){
   if(minutes.length!=6)return false;
   if(!(minutes[0]<minutes[1]&&minutes[1]<minutes[2]&&minutes[2]<minutes[3]&&minutes[3]<minutes[4]))return false;
   EnumMap<PrayerTimes.Prayer,Instant> estimate=PrayerTimes.calculate(date,city,PrayerTimes.Method.TEHRAN);
   for(int i=0;i<6;i++){
    if(minutes[i]<0||minutes[i]>=1440||estimate.get(KINDS[i])==null)return false;
    LocalTime e=estimate.get(KINDS[i]).atZone(city.zone).toLocalTime();int delta=Math.abs(e.getHour()*60+e.getMinute()-minutes[i]);
    if(Math.min(delta,1440-delta)>25)return false;
   }return true;
 }
 static String encode(List<int[]> rows){StringJoiner s=new StringJoiner(";");for(int[] row:rows){StringJoiner r=new StringJoiner(",");for(int v:row)r.add(Integer.toString(v));s.add(r.toString());}return s.toString();}
 static List<int[]> decode(String data,int year,PrayerTimes.City city){
   if(data==null||data.length()>18000)return Collections.emptyList();
   try{String[] rows=data.split(";",-1);LocalDate start=LocalCalendar.yearStart(year);int days=(int)(LocalCalendar.yearStart(year+1).toEpochDay()-start.toEpochDay());if(rows.length!=days)return Collections.emptyList();
     List<int[]> values=new ArrayList<>();for(int d=0;d<days;d++){
       String[] fields=rows[d].split(",",-1);if(fields.length!=6)return Collections.emptyList();
       int[] row=new int[6];for(int i=0;i<6;i++)row[i]=Integer.parseInt(fields[i]);
       if(!plausible(row,start.plusDays(d),city))return Collections.emptyList();values.add(row);
     }return values;
   }catch(RuntimeException bad){return Collections.emptyList();}
 }
 static void apply(EnumMap<PrayerTimes.Prayer,Instant> values,LocalDate day,PrayerTimes.City city,int[] row){
   if(!plausible(row,day,city))return;
   for(int i=0;i<6;i++){
     LocalDate civil=day;if(KINDS[i]==PrayerTimes.Prayer.MIDNIGHT&&row[i]<720)civil=day.plusDays(1);
     values.put(KINDS[i],civil.atTime(row[i]/60,row[i]%60).atZone(city.zone).toInstant());
   }
 }
}
