package ir.hsuite.companion;
import android.content.*;
import android.graphics.RectF;
import android.graphics.pdf.PdfRenderer;
import android.graphics.pdf.content.PdfPageTextContent;
import android.net.ConnectivityManager;
import android.net.Network;
import android.net.NetworkCapabilities;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.os.ParcelFileDescriptor;
import java.io.*;
import java.net.*;
import javax.net.ssl.HttpsURLConnection;
import java.nio.charset.StandardCharsets;
import java.time.*;
import java.util.*;
import java.util.concurrent.*;

/** Local-only annual table cache, opt-in fetch from calendar.ut.ac.ir. Android 15+ extracts PDF with native API. */
final class OfficialPrayerSource {
 private static final long RETRY=30*60*1000L, REFRESH=24*60*60*1000L;
 private static final ExecutorService WORK=Executors.newSingleThreadExecutor();
 private static final Set<String> IN_FLIGHT=new HashSet<>();
 private static final int HTML_LIMIT=1024*1024, PDF_LIMIT=4*1024*1024;
 private static final String OPT_IN="officialPrayerTable";
 private static final Map<String,Cache> MEMORY=new HashMap<>();
 private static final class Cache {
   final String encoded, source, cityKey;final List<int[]> rows;
   Cache(String e,String s,String k,List<int[]> r){encoded=e;source=s;cityKey=k;rows=r;}
 }
 private static SharedPreferences store(Context c){return c.getSharedPreferences("official_prayers_v1",Context.MODE_PRIVATE);}
 static boolean enabled(CalendarPrefs p){return p.prefs.getBoolean(OPT_IN,false);}
 static void setEnabled(Context c,CalendarPrefs p,boolean value){p.prefs.edit().putBoolean(OPT_IN,value).apply();ensureScheduled(c,p);}
 static void ensureScheduled(Context c,CalendarPrefs p){
   android.app.job.JobScheduler scheduler=c.getSystemService(android.app.job.JobScheduler.class);if(scheduler==null)return;
   boolean suitable=OfficialPrayerTable.eligible(enabled(p),Build.VERSION.SDK_INT,OfficialPrayerTable.city(p.city(),p.travelMode())!=null);
   try{
     if(!suitable){scheduler.cancel(OfficialPrayerJob.PERIODIC);scheduler.cancel(OfficialPrayerJob.ONLINE);return;}
     ComponentName target=new ComponentName(c,OfficialPrayerJob.class);
     if(scheduler.getPendingJob(OfficialPrayerJob.PERIODIC)==null)scheduler.schedule(new android.app.job.JobInfo.Builder(OfficialPrayerJob.PERIODIC,target)
       .setRequiredNetworkType(android.app.job.JobInfo.NETWORK_TYPE_ANY).setPeriodic(12*60*60*1000L,2*60*60*1000L).setPersisted(true).build());
     int year=year(LocalDate.now(p.city().zone));String k=key(OfficialPrayerTable.city(p.city(),p.travelMode()),year);
     long now=System.currentTimeMillis(),saved=store(c).getLong(k+"_saved",0),last=store(c).getLong(k+"_attempt",0);
     boolean due=OfficialPrayerTable.due(cache(c,p,year)!=null,now,saved,REFRESH);
     if(due&&scheduler.getPendingJob(OfficialPrayerJob.ONLINE)==null){
       long delay=OfficialPrayerTable.retryDelay(now,last,RETRY);
       scheduler.schedule(new android.app.job.JobInfo.Builder(OfficialPrayerJob.ONLINE,target)
         .setRequiredNetworkType(android.app.job.JobInfo.NETWORK_TYPE_ANY).setMinimumLatency(delay).setPersisted(true).build());
     }
   }catch(RuntimeException ignored){/* User-initiated refresh remains available if scheduling is restricted. */}
 }
 private static String key(OfficialPrayerTable.CitySource city,int year){return city.id()+"_"+year;}
 private static int year(LocalDate day){return LocalCalendar.fromGregorian(day).year;}
 private static Cache cache(Context c,CalendarPrefs p,int year){
   if(!enabled(p))return null;
   PrayerTimes.City city=p.city();OfficialPrayerTable.CitySource official=OfficialPrayerTable.city(city,p.travelMode());
   if(official==null)return null;
   String key=key(official,year);SharedPreferences s=store(c);
   String encoded=s.getString(key+"_rows",""),source=s.getString(key+"_source","");
   if(encoded.isEmpty()||source.isEmpty())return null;
   String cityKey=PrayerLocationPolicy.key(city);
   synchronized(MEMORY){
     Cache found=MEMORY.get(key);
     if(found!=null&&found.encoded.equals(encoded)&&found.source.equals(source)&&found.cityKey.equals(cityKey))return found;
     try{
       if(!OfficialPrayerTable.validPdf(URI.create(source),official,year))return null;
       List<int[]> rows=OfficialPrayerTable.decode(encoded,year,city);
       if(rows.isEmpty())return null;
       Cache loaded=new Cache(encoded,source,cityKey,rows);
       if(MEMORY.size()>=6)MEMORY.clear();MEMORY.put(key,loaded);return loaded;
     }catch(RuntimeException bad){return null;}
   }
 }
 private static int[] row(Context c,CalendarPrefs p,LocalDate day){
   int year=year(day);Cache cache=cache(c,p,year);
   if(cache==null)return null;int i=(int)(day.toEpochDay()-LocalCalendar.yearStart(year).toEpochDay());
   return i>=0&&i<cache.rows.size()?cache.rows.get(i):null;
 }
 static EnumMap<PrayerTimes.Prayer,Instant> values(Context c,CalendarPrefs p,LocalDate day){
   PrayerTimes.City city=p.city();
   EnumMap<PrayerTimes.Prayer,Instant> result=PrayerTimes.calculate(day,city,p.method());
   int[] official=row(c,p,day);if(official!=null)OfficialPrayerTable.apply(result,day,city,official);return result;
 }
 static Optional<PrayerTimes.Next> next(Context c,CalendarPrefs p,Instant now,Set<PrayerTimes.Prayer> enabled){
   PrayerTimes.City city=p.city();LocalDate day=now.atZone(city.zone).toLocalDate();PrayerTimes.Next next=null;
   for(int d=-1;d<=1;d++)for(var e:values(c,p,day.plusDays(d)).entrySet())
     if(e.getKey().alarmable()&&enabled.contains(e.getKey())&&e.getValue().isAfter(now)&&(next==null||e.getValue().isBefore(next.instant)))next=new PrayerTimes.Next(e.getKey(),e.getValue());
   return Optional.ofNullable(next);
 }
 static boolean isOfficial(Context c,CalendarPrefs p,LocalDate day,PrayerTimes.Prayer prayer){
   return OfficialPrayerTable.contains(prayer)&&row(c,p,day)!=null;
 }
 static String label(Context c,CalendarPrefs p,LocalDate day){
   if(!enabled(p))return p.method().label+" (تقریبی)";
   if(row(c,p,day)!=null)return "جدول رسمی دانشگاه تهران (ذخیره‌شده)؛ عصر و عشا محاسبه‌ای";
   if(OfficialPrayerTable.city(p.city(),p.travelMode())==null)return "جدول رسمی برای مکان ثابتِ فعلی موجود نیست؛ "+p.method().label+" (تقریبی)";
   if(Build.VERSION.SDK_INT<35)return "دریافت جدول رسمی به اندروید ۱۵ یا جدیدتر نیاز دارد؛ "+p.method().label+" (تقریبی)";
   int year=year(day);String k=key(OfficialPrayerTable.city(p.city(),p.travelMode()),year);
   synchronized(IN_FLIGHT){if(IN_FLIGHT.contains(k))return "در حال دریافت جدول رسمی؛ فعلاً "+p.method().label+" (تقریبی)";}
   if(!connected(c))return "اینترنت در دسترس نیست و جدول ذخیره نشده؛ "+p.method().label+" (تقریبی)";
   return "جدول رسمی "+LocalCalendar.fa(year)+" هنوز دریافت/تأیید نشده است؛ "+p.method().label+" (تقریبی)";
 }
 private static boolean connected(Context c){
   ConnectivityManager cm=c.getSystemService(ConnectivityManager.class);
   if(cm==null)return false;
   Network n=cm.getActiveNetwork();if(n==null)return false;
   NetworkCapabilities caps=cm.getNetworkCapabilities(n);
   return caps!=null&&caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET);
 }
 static boolean refresh(Context owner,CalendarPrefs prefs,Runnable callback){
   if(!enabled(prefs)||Build.VERSION.SDK_INT<35)return false;
   Context c=owner.getApplicationContext();PrayerTimes.City city=prefs.city();
   OfficialPrayerTable.CitySource official=OfficialPrayerTable.city(city,prefs.travelMode());
   if(official==null||!connected(c))return false;
   LocalDate today=LocalDate.now(city.zone);int year=year(today);String k=key(official,year);
   SharedPreferences s=store(c);long now=System.currentTimeMillis(),last=s.getLong(k+"_attempt",0);
   if(OfficialPrayerTable.retryDelay(now,last,RETRY)>0)return false;
   long saved=s.getLong(k+"_saved",0);
   if(!OfficialPrayerTable.due(cache(c,prefs,year)!=null,now,saved,REFRESH))return false;
   synchronized(IN_FLIGHT){if(!IN_FLIGHT.isEmpty())return false;IN_FLIGHT.add(k);}
   s.edit().putLong(k+"_attempt",now).apply();
   WORK.execute(()->{
     boolean updated=false;
     try {
       if(!matches(c,official))return;
       URI pdf=resolve(official,year);if(pdf==null)throw new IOException("No published source for selected city and year");
       if(!matches(c,official))return;
       File f=File.createTempFile("official-prayers-",".pdf",c.getCacheDir());
       try{
         byte[] data=read(pdf,PDF_LIMIT);
         if(data.length<5||!new String(data,0,5,StandardCharsets.US_ASCII).equals("%PDF-"))throw new IOException("Expected official PDF");
         try(OutputStream out=new FileOutputStream(f)){out.write(data);}
         List<int[]> rows=extract35(f,official,year,city);
         // Only publish a complete, verified year. Never overwrite good offline cache with invalid data.
         String encoded=OfficialPrayerTable.encode(rows);
         if(OfficialPrayerTable.decode(encoded,year,city).size()!=rows.size())throw new IOException("Invalid date coverage");
         CalendarPrefs current=new CalendarPrefs(c);OfficialPrayerTable.CitySource effective=OfficialPrayerTable.city(current.city(),current.travelMode());
         if(enabled(current)&&effective!=null&&effective.id().equals(official.id())){
           updated=s.edit().putString(k+"_rows",encoded).putString(k+"_source",pdf.toASCIIString()).putLong(k+"_saved",System.currentTimeMillis()).commit();
         }
       }finally{if(f.exists())f.delete();}
     }catch(IOException|RuntimeException ignored){/* UI exposes approximate fallback and preserves last good cache. */}
     finally{
       synchronized(IN_FLIGHT){IN_FLIGHT.remove(k);}
       final boolean success=updated;
       new Handler(Looper.getMainLooper()).post(()->{
         if(success){PrayerAlarm.schedule(c);CalendarWidget.updateAll(c);}
         if(callback!=null)callback.run();
         CalendarPrefs current=new CalendarPrefs(c);if(enabled(current)&&!matches(c,official))ensureScheduled(c,current);
       });
     }
   });
   return true;
 }
 private static boolean matches(Context c,OfficialPrayerTable.CitySource expected){
   CalendarPrefs current=new CalendarPrefs(c);
   OfficialPrayerTable.CitySource effective=OfficialPrayerTable.city(current.city(),current.travelMode());
   return enabled(current)&&effective!=null&&effective.id().equals(expected.id());
 }
 // Read at most two index pages. A pinned, verified 1405 URL avoids dependency on fragile Liferay HTML.
 private static URI resolve(OfficialPrayerTable.CitySource city,int year)throws IOException{
   URI pinned=city.pinned(year);
   if(pinned!=null&&OfficialPrayerTable.validPdf(pinned,city,year))return pinned;
   URI index=OfficialPrayerTable.indexUri();
   URI annual=OfficialPrayerTable.yearLink(new String(read(index,HTML_LIMIT),StandardCharsets.UTF_8),year);
   if(annual==null)return null;
   return OfficialPrayerTable.cityLink(new String(read(annual,HTML_LIMIT),StandardCharsets.UTF_8),annual,city,year);
 }
 private static byte[] read(URI uri,int limit)throws IOException{
   if(!OfficialPrayerTable.officialHost(uri))throw new IOException("Unexpected host");
   HttpsURLConnection c=(HttpsURLConnection)URI.create(uri.toASCIIString()).toURL().openConnection();
   c.setInstanceFollowRedirects(false);c.setConnectTimeout(12000);c.setReadTimeout(15000);
   c.setUseCaches(false);c.setRequestProperty("Accept",limit==PDF_LIMIT?"application/pdf":"text/html");
   try{
     if(c.getResponseCode()!=200||c.getContentLengthLong()>limit)throw new IOException("Invalid source response");
     try(InputStream in=c.getInputStream();ByteArrayOutputStream out=new ByteArrayOutputStream()){
       byte[] buf=new byte[8192];int n;long deadline=System.nanoTime()+35_000_000_000L;
       while((n=in.read(buf))!=-1){if(out.size()+n>limit||System.nanoTime()>deadline)throw new IOException("Source too large or slow");out.write(buf,0,n);}
       return out.toByteArray();
     }
   }finally{c.disconnect();}
 }
 private static List<int[]> extract35(File file,OfficialPrayerTable.CitySource source,int year,PrayerTimes.City city)throws IOException{
   if(Build.VERSION.SDK_INT<35)throw new IOException("PDF text extraction unavailable");
   try(ParcelFileDescriptor fd=ParcelFileDescriptor.open(file,ParcelFileDescriptor.MODE_READ_ONLY);
       PdfRenderer renderer=new PdfRenderer(fd)){
     if(renderer.getPageCount()!=12)throw new IOException("Expected twelve monthly pages");
     List<int[]> out=new ArrayList<>();
     for(int i=0;i<12;i++)try(PdfRenderer.Page page=renderer.openPage(i)){
       List<String> lines=new ArrayList<>();List<OfficialPrayerTable.TextCell> cells=new ArrayList<>();StringBuilder header=new StringBuilder();
       List<PdfPageTextContent> contents=page.getTextContents();
       if(contents.size()>10000)throw new IOException("Unexpected page geometry");
       for(PdfPageTextContent content:contents){
         String text=content.getText();if(text==null||text.length()>20000||header.length()+text.length()>160000)throw new IOException("Unexpected text size");
         header.append(text).append(' ');
         String[] parts=text.split("\\R");
         Collections.addAll(lines,parts);
         List<RectF> bounds=content.getBounds();
         if(bounds.size()==parts.length){
           for(int n=0;n<bounds.size();n++){RectF r=bounds.get(n);cells.add(new OfficialPrayerTable.TextCell(r.left,r.centerY(),parts[n]));}
         }else if(bounds.size()==1){RectF r=bounds.get(0);cells.add(new OfficialPrayerTable.TextCell(r.left,r.centerY(),text));}
       }
       if(!OfficialPrayerTable.header(header.toString(),year,i+1,source))throw new IOException("Page city/year/month mismatch");
       lines.addAll(OfficialPrayerTable.coordinateLines(cells));
       Map<Integer,int[]> month=OfficialPrayerTable.month(lines,year,i+1,city);
       out.addAll(month.values());
     }
     return out;
   }
 }
}
