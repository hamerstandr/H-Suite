package ir.hsuite.companion;
import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.os.Build;
import java.time.*;
import java.util.*;

/** Opt-in, single bounded next reminder. On permission denial no sound is forced. */
public final class PrayerAlarm extends BroadcastReceiver {
 private static final String ACTION="ir.hsuite.companion.PRAYER_REMINDER", CHANNEL="calendar_prayers_v1";
 static boolean notificationAllowed(Context c){
   NotificationManager manager=c.getSystemService(NotificationManager.class);
   if(Build.VERSION.SDK_INT>=33&&c.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)return false;
   if(!manager.areNotificationsEnabled())return false;
   NotificationChannel primary=manager.getNotificationChannel(CHANNEL);
   if(primary!=null&&primary.getImportance()==NotificationManager.IMPORTANCE_NONE)return false;
   NotificationChannel local=manager.getNotificationChannel(CHANNEL+"_local");
   return !new CalendarPrefs(c).audioEnabled()||local==null||local.getImportance()!=NotificationManager.IMPORTANCE_NONE;
 }
 static boolean exactAllowed(Context c){return Build.VERSION.SDK_INT<31||c.getSystemService(AlarmManager.class).canScheduleExactAlarms();}
 static PendingIntent alarmIntent(Context c,boolean create){
   Intent i=new Intent(c,PrayerAlarm.class).setAction(ACTION);
   return PendingIntent.getBroadcast(c,614,i,PendingIntent.FLAG_IMMUTABLE|(create?PendingIntent.FLAG_UPDATE_CURRENT:PendingIntent.FLAG_NO_CREATE));
 }
 static void schedule(Context c){
   CalendarPrefs p=new CalendarPrefs(c);AlarmManager manager=c.getSystemService(AlarmManager.class);
   PendingIntent old=alarmIntent(c,false);if(old!=null){manager.cancel(old);old.cancel();}
   p.prefs.edit().remove("scheduledPrayer").remove("scheduledAt").remove("scheduledLocation").apply();
   if(!notificationAllowed(c)||p.enabled().isEmpty())return;
   PrayerTimes.City city=p.city();Instant now=Instant.now();Optional<PrayerTimes.Next> next=PrayerTimes.next(now,city,p.method(),p.enabled());
   long when=next.map(n->n.instant.toEpochMilli()).orElse(Long.MAX_VALUE);
   long refresh=now.atZone(city.zone).toLocalDate().plusDays(1).atStartOfDay(city.zone).toInstant().toEpochMilli()+1000;
   if(p.travelAvailable())refresh=Math.min(refresh,p.travelMeasured()+PrayerLocationPolicy.MAX_AGE_MS+1);
   PendingIntent pending=alarmIntent(c,true);
   if(refresh<when){manager.set(AlarmManager.RTC,Math.max(now.toEpochMilli()+1000,refresh),pending);return;}
   p.prefs.edit().putString("scheduledPrayer",next.get().prayer.name()).putLong("scheduledAt",when).putString("scheduledLocation",PrayerLocationPolicy.key(city)).apply();
   try{if(exactAllowed(c))manager.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pending);else manager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pending);}
   catch(SecurityException denied){manager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pending);}
 }
 static boolean timely(long scheduled,long now){return scheduled>0&&now>=scheduled-30000&&now<=scheduled+15*60*1000L;}
 @Override public void onReceive(Context c,Intent intent){
   if(CalendarWidget.REFRESH.equals(intent.getAction())){CalendarWidget.updateAll(c);return;}
   if(ACTION.equals(intent.getAction())){
     CalendarPrefs p=new CalendarPrefs(c);long when=p.prefs.getLong("scheduledAt",0);PrayerTimes.Prayer prayer=null;
     try{prayer=PrayerTimes.Prayer.valueOf(p.prefs.getString("scheduledPrayer",""));}catch(IllegalArgumentException ignored){}
     if(prayer!=null&&p.enabled(prayer)&&notificationAllowed(c)&&timely(when,System.currentTimeMillis())&&PrayerLocationPolicy.key(p.city()).equals(p.prefs.getString("scheduledLocation",""))){
       NotificationManager manager=c.getSystemService(NotificationManager.class);
       boolean customStarted=false;
       if(prayer.audioPrayer()&&p.audioEnabled()&&PrayerAudioService.allowed(c)){
         try{c.startForegroundService(new Intent(c,PrayerAudioService.class).setAction("play"));customStarted=true;}catch(RuntimeException ignored){}
       }
       String channelId=customStarted?CHANNEL+"_local":CHANNEL;
       NotificationChannel channel=new NotificationChannel(channelId,"یادآوری اوقات شرعی"+(customStarted?" (فایل محلی) ":""),NotificationManager.IMPORTANCE_DEFAULT);
       if(customStarted)channel.setSound(null,null);
       channel.setDescription("صدای اعلان انتخابی اندروید؛ بدون پخش خودکار اذان یا تغییر صدای سیستم");manager.createNotificationChannel(channel);
       PendingIntent open=PendingIntent.getActivity(c,616,new Intent(c,CalendarActivity.class),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
       Notification n=new Notification.Builder(c,channelId).setSmallIcon(R.drawable.hsuite_icon).setContentTitle(prayer.label)
         .setContentText(p.city().name+" • "+PrayerTimes.time(Instant.ofEpochMilli(when),p.city().zone)+" (محاسبه تقریبی)").setContentIntent(open).setAutoCancel(true).build();
       try{manager.notify(615+prayer.ordinal(),n);}catch(SecurityException ignored){}
     }
   }
   schedule(c);CalendarWidget.updateAll(c);
 }
}
