package ir.hsuite.companion;
import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.os.Build;
import android.media.AudioAttributes;
import android.media.RingtoneManager;
import java.time.*;
import java.util.*;

/** Opt-in, single bounded next reminder. On permission denial no sound is forced. */
public final class PrayerAlarm extends BroadcastReceiver {
 private static final String ACTION="ir.hsuite.companion.PRAYER_REMINDER", CHANNEL="calendar_prayers_v1", SILENT_CHANNEL="calendar_prayers_visual_v2";
 static boolean notificationAllowed(Context c){
   NotificationManager manager=c.getSystemService(NotificationManager.class);
   if(Build.VERSION.SDK_INT>=33&&c.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)return false;
   if(!manager.areNotificationsEnabled())return false;
   NotificationChannel primary=manager.getNotificationChannel(CHANNEL);
   if(primary!=null&&primary.getImportance()==NotificationManager.IMPORTANCE_NONE)return false;
   NotificationChannel local=manager.getNotificationChannel(CHANNEL+"_local");
   NotificationChannel visual=manager.getNotificationChannel(SILENT_CHANNEL);
   return !new CalendarPrefs(c).audioEnabled()||
       (local==null||local.getImportance()!=NotificationManager.IMPORTANCE_NONE)&&
       (visual==null||visual.getImportance()!=NotificationManager.IMPORTANCE_NONE);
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
   PrayerTimes.City city=p.city();Instant now=Instant.now();Optional<PrayerTimes.Next> next=p.nextPrayer(now,p.enabled());
   long when=next.map(n->n.instant.toEpochMilli()).orElse(Long.MAX_VALUE);
   long refresh=now.atZone(city.zone).toLocalDate().plusDays(1).atStartOfDay(city.zone).toInstant().toEpochMilli()+1000;
   if(p.travelAvailable())refresh=Math.min(refresh,p.travelMeasured()+PrayerLocationPolicy.MAX_AGE_MS+1);
   PendingIntent pending=alarmIntent(c,true);
   if(refresh<when){manager.set(AlarmManager.RTC,Math.max(now.toEpochMilli()+1000,refresh),pending);return;}
   p.prefs.edit().putString("scheduledPrayer",next.get().prayer.name()).putLong("scheduledAt",when).putString("scheduledLocation",PrayerLocationPolicy.key(city)).apply();
   try{if(exactAllowed(c))manager.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pending);else manager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pending);}
   catch(SecurityException denied){manager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP,when,pending);}
 }
 private static boolean matchesScheduled(CalendarPrefs p,PrayerTimes.Prayer prayer,long when){
   Instant scheduled=Instant.ofEpochMilli(when);LocalDate day=scheduled.atZone(p.city().zone).toLocalDate();
   return scheduled.equals(p.prayerTimes(day).get(prayer))||scheduled.equals(p.prayerTimes(day.minusDays(1)).get(prayer));
 }
 static boolean timely(long scheduled,long now){return PrayerAlertPolicy.timely(scheduled,now);}
 static void recordStatus(Context c,String message){
   new CalendarPrefs(c).prefs.edit().putString("lastPrayerAudioStatus",message)
       .putLong("lastPrayerAudioAt",System.currentTimeMillis()).apply();
 }
 static boolean fullScreenAllowed(Context c){return Build.VERSION.SDK_INT<34||c.getSystemService(NotificationManager.class).canUseFullScreenIntent();}
 private static String source(CalendarPrefs p,PrayerTimes.Prayer prayer,long when){
   return p.prayerIsOfficialAt(Instant.ofEpochMilli(when),prayer)?"جدول رسمی":"محاسبه تقریبی";
 }
 static void publish(Context c,PrayerTimes.Prayer prayer,long when,boolean custom,String message,boolean retry){
   if(!notificationAllowed(c))return;
   NotificationManager manager=c.getSystemService(NotificationManager.class);
   NotificationChannel sound=new NotificationChannel(CHANNEL,"اوقات شرعی و اذان",NotificationManager.IMPORTANCE_HIGH);
   sound.setDescription("اعلان وقت انتخابی با صدای معمول اندروید");
   if(manager.getNotificationChannel(CHANNEL)==null)sound.setSound(RingtoneManager.getDefaultUri(RingtoneManager.TYPE_NOTIFICATION),
       new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_NOTIFICATION).build());
   NotificationChannel silent=new NotificationChannel(SILENT_CHANNEL,"نمایش هنگام پخش اذان",NotificationManager.IMPORTANCE_HIGH);
   silent.setDescription("نمایش بدون صدای تکراری در هنگام پخش صدای انتخابی");silent.setSound(null,null);
   manager.createNotificationChannel(sound);manager.createNotificationChannel(silent);
   CalendarPrefs p=new CalendarPrefs(c);
   Intent target=new Intent(c,PrayerAlertActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP).putExtra("prayer",prayer.name()).putExtra("when",when)
       .putExtra("city",p.city().name).putExtra("zone",p.city().zone.getId())
       .putExtra("prayerSource",source(p,prayer,when)).putExtra("prayerWasOfficial",p.prayerIsOfficialAt(Instant.ofEpochMilli(when),prayer));
   PendingIntent open=PendingIntent.getActivity(c,640+prayer.ordinal(),target,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
   Notification.Builder builder=new Notification.Builder(c,custom?SILENT_CHANNEL:CHANNEL)
       .setSmallIcon(R.drawable.hsuite_icon).setContentTitle(prayer.label)
       .setContentText(p.city().name+" • "+PrayerTimes.time(Instant.ofEpochMilli(when),p.city().zone)+" • "+source(p,prayer,when)+(message.isEmpty()?"":" • "+message))
       .setContentIntent(open).addAction(new Notification.Action.Builder(R.drawable.hsuite_icon,"نمایش صفحه اذان",open).build()).setAutoCancel(true).setCategory(Notification.CATEGORY_ALARM)
       .setVisibility(Notification.VISIBILITY_PRIVATE);
   if(!message.isEmpty())builder.setStyle(new Notification.BigTextStyle().bigText(p.city().name+" • "+message));
   if(PrayerAlertPolicy.showFullScreen(prayer.audioPrayer(),p.prefs.getBoolean("prayerFullScreen",true),fullScreenAllowed(c),retry))builder.setFullScreenIntent(open,true);
   try{manager.notify(615+prayer.ordinal(),builder.build());}catch(SecurityException ignored){}
 }
 static void fallback(Context c,Intent intent,String reason){
   recordStatus(c,reason);
   if(intent==null||!"play".equals(intent.getAction()))return;
   try{
     PrayerTimes.Prayer prayer=PrayerTimes.Prayer.valueOf(intent.getStringExtra("prayer"));
     long when=intent.getLongExtra("when",0);
     if(timely(when,System.currentTimeMillis())&&new CalendarPrefs(c).enabled(prayer)){
       c.getSystemService(NotificationManager.class).cancel(615+prayer.ordinal());
       publish(c,prayer,when,!PrayerAudioService.allowed(c),reason,true);
     }
   }catch(IllegalArgumentException|NullPointerException ignored){}
 }
 @Override public void onReceive(Context c,Intent intent){
   if(CalendarWidget.REFRESH_ONE.equals(intent.getAction())){if(CalendarWidget.refreshOne(c,intent.getIntExtra(android.appwidget.AppWidgetManager.EXTRA_APPWIDGET_ID,-1)))android.widget.Toast.makeText(c,"ابزارک به‌روز شد",android.widget.Toast.LENGTH_SHORT).show();return;}
   if(CalendarWidget.CLOCK_REFRESH.equals(intent.getAction())){CalendarWidget.refreshIndependentClocks(c);return;}
   if(CalendarWidget.REFRESH.equals(intent.getAction())){CalendarWidget.updateAll(c);return;}
   if(ACTION.equals(intent.getAction())){
     CalendarPrefs p=new CalendarPrefs(c);long when=p.prefs.getLong("scheduledAt",0);PrayerTimes.Prayer prayer=null;
     try{prayer=PrayerTimes.Prayer.valueOf(p.prefs.getString("scheduledPrayer",""));}catch(IllegalArgumentException ignored){}
     if(prayer!=null&&p.enabled(prayer)&&notificationAllowed(c)&&timely(when,System.currentTimeMillis())&&PrayerLocationPolicy.key(p.city()).equals(p.prefs.getString("scheduledLocation",""))&&matchesScheduled(p,prayer,when)){
       boolean customStarted=false,policyBlocked=false;String message="";
       if(prayer.audioPrayer()&&p.audioEnabled()){
         String reason=PrayerAudioService.blockReason(c);
         policyBlocked=!reason.isEmpty();
         if(reason.isEmpty()){
           try{c.startForegroundService(new Intent(c,PrayerAudioService.class).setAction("play")
                 .putExtra("prayer",prayer.name()).putExtra("when",when));customStarted=true;}
           catch(RuntimeException denied){reason="اجرای پخش پس‌زمینه توسط اندروید مجاز نبود";}
         }
         if(!customStarted){recordStatus(c,reason);message=reason;}
       }else {
         NotificationChannel channel=c.getSystemService(NotificationManager.class).getNotificationChannel(CHANNEL);
         String status=channel!=null&&channel.getSound()==null?"صدای کانال اعلان خاموش است؛ صدای هشدار را در تنظیم اذان‌گو فعال کنید":"اعلان معمول؛ پخش فایل انتخابی فعال نیست";
         recordStatus(c,status);if(prayer.audioPrayer()&&p.hasAudio())message=status;
       }
       // In a blocked audio state show the reminder without playing a competing notification sound.
       if(prayer.audioPrayer()&&p.prefs.getBoolean("prayerFullScreen",true)&&!fullScreenAllowed(c))message+=(message.isEmpty()?"":" • ")+"مجوز نمایش تمام‌صفحه داده نشده؛ اعلان را لمس کنید";
       publish(c,prayer,when,customStarted||policyBlocked,message,false);
     }
   }
   schedule(c);CalendarWidget.updateAll(c);
 }
}
