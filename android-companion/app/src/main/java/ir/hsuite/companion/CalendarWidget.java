package ir.hsuite.companion;
import android.app.PendingIntent;
import android.app.AlarmManager;
import android.appwidget.*;
import android.content.*;
import android.os.SystemClock;
import android.widget.RemoteViews;
import java.time.*;
import java.util.*;

/** Independent home-screen providers share one read-only local calendar snapshot. */
public class CalendarWidget extends AppWidgetProvider {
 static final String REFRESH="ir.hsuite.companion.CALENDAR_WIDGET_REFRESH";
 static final Class<?>[] PROVIDERS={CalendarWidget.class,CalendarPrayerWidget.class,CalendarOccasionWidget.class};
 @Override public void onUpdate(Context c,AppWidgetManager manager,int[] ids){for(int id:ids)update(c,manager,id);scheduleRefresh(c);}
 @Override public void onDisabled(Context c){scheduleRefresh(c);}
 @Override public void onAppWidgetOptionsChanged(Context c,AppWidgetManager manager,int id,android.os.Bundle options){update(c,manager,id);}
 static void updateAll(Context c){
   AppWidgetManager m=AppWidgetManager.getInstance(c);
   for(Class<?> type:PROVIDERS)for(int id:m.getAppWidgetIds(new ComponentName(c,type)))update(c,m,id);scheduleRefresh(c);
 }
 // One non-wakeup refresh alarm, independent of prayer reminders and exact-alarm permission.
 private static void scheduleRefresh(Context c){
   AppWidgetManager widgets=AppWidgetManager.getInstance(c);
   boolean present=false;for(Class<?> provider:PROVIDERS)present|=widgets.getAppWidgetIds(new ComponentName(c,provider)).length>0;
   AlarmManager alarms=c.getSystemService(AlarmManager.class);
   PendingIntent refresh=PendingIntent.getBroadcast(c,640,new Intent(c,PrayerAlarm.class).setAction(REFRESH),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
   alarms.cancel(refresh);if(!present){refresh.cancel();return;}
   Instant now=Instant.now();CalendarPrefs p=new CalendarPrefs(c);
   Instant midnight=LocalCalendar.today().plusDays(1).atStartOfDay(LocalCalendar.IRAN).toInstant();
   Instant prayerMidnight=now.atZone(p.city().zone).toLocalDate().plusDays(1).atStartOfDay(p.city().zone).toInstant();
   if(prayerMidnight.isBefore(midnight))midnight=prayerMidnight;
   if(p.travelAvailable()){Instant expiry=Instant.ofEpochMilli(p.travelMeasured()+PrayerLocationPolicy.MAX_AGE_MS+1);if(expiry.isBefore(midnight))midnight=expiry;}
   Instant next=PrayerTimes.nextDisplay(now,p.city(),p.method()).map(n->n.instant).orElse(midnight);
   long when=(next.isBefore(midnight)?next:midnight).toEpochMilli()+1000;
   alarms.set(AlarmManager.RTC,when,refresh);
 }
 private static PendingIntent open(Context c,int id,boolean prayers){
   return PendingIntent.getActivity(c,100000+id*2+(prayers?1:0),new Intent(c,CalendarActivity.class)
      .putExtra("prayers",prayers),PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE);
 }
 private static void update(Context c,AppWidgetManager m,int id){
   AppWidgetProviderInfo info=m.getAppWidgetInfo(id);
   if(info==null)return;
   boolean full=info.provider.getClassName().equals(CalendarPrayerWidget.class.getName());
   boolean occasionOnly=info.provider.getClassName().equals(CalendarOccasionWidget.class.getName());
   CalendarPrefs p=new CalendarPrefs(c);LocalDate today=full?LocalDate.now(p.city().zone):LocalCalendar.today();
   LocalCalendar.Date d=LocalCalendar.fromGregorian(today);
   boolean light=c.getSharedPreferences("MainActivity",Context.MODE_PRIVATE).getBoolean("light",false);
   int ink=light?0xff173d35:0xfff4fff9,muted=light?0xff385c54:0xffc7e8db,accent=light?0xff006b49:0xff91f5b9;
   int height=m.getAppWidgetOptions(id).getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_HEIGHT,206);
   boolean compact=full&&height>0&&height<185;
   RemoteViews v=new RemoteViews(c.getPackageName(),full?(compact?R.layout.calendar_widget_prayer_compact:R.layout.calendar_widget_prayer):occasionOnly?R.layout.calendar_widget_occasion:R.layout.calendar_widget);
   v.setInt(R.id.widget_root,"setBackgroundResource",light?R.drawable.calendar_widget_glass_light:R.drawable.calendar_widget_glass);
   v.setTextViewText(R.id.widget_date,d.label());v.setTextColor(R.id.widget_date,ink);
   List<OccasionTable.Item> events=new OccasionTable(c).forDate(d);
   v.setTextViewText(R.id.widget_occasion,events.isEmpty()?"امروز":events.get(0).title);v.setTextColor(R.id.widget_occasion,muted);
   if(occasionOnly){
     int count=0;try{count=p.entries(today).size();}catch(IllegalStateException ignored){}
     v.setTextViewText(R.id.widget_prayer,count==0?"بدون یادداشت شخصی":LocalCalendar.fa(count)+" رویداد شخصی");v.setTextColor(R.id.widget_prayer,accent);
   }else{
     Instant now=Instant.now();
     Optional<PrayerTimes.Next> next=PrayerTimes.nextDisplay(now,p.city(),p.method());
     v.setTextViewText(R.id.widget_prayer,next.map(n->n.prayer.label+"  "+PrayerTimes.time(n.instant,p.city().zone)+"  •  "+p.city().name).orElse(p.city().name+" • اوقات شرعی"));
     v.setTextColor(R.id.widget_prayer,accent);
     v.setTextColor(R.id.widget_clock,ink);
     if(full){
       v.setString(R.id.widget_clock,"setTimeZone",p.city().zone.getId());
       v.setTextViewTextSize(R.id.widget_clock,android.util.TypedValue.COMPLEX_UNIT_SP,compact?26:38);
       v.setTextViewTextSize(R.id.widget_date,android.util.TypedValue.COMPLEX_UNIT_SP,compact?12:16);
       v.setViewVisibility(R.id.widget_occasion,compact?android.view.View.GONE:android.view.View.VISIBLE);
       v.setViewVisibility(R.id.widget_status,compact?android.view.View.GONE:android.view.View.VISIBLE);
       int[] cells={R.id.widget_fajr,R.id.widget_sunrise,R.id.widget_noon,R.id.widget_sunset,R.id.widget_maghrib,R.id.widget_midnight};
       PrayerTimes.Prayer[] kinds=PrayerTimes.DISPLAY;
       Map<PrayerTimes.Prayer,Instant> times=PrayerTimes.calculate(LocalDate.now(p.city().zone),p.city(),p.method());
       for(int i=0;i<cells.length;i++){PrayerTimes.Prayer k=kinds[i];boolean selected=next.map(n->n.prayer==k).orElse(false);
         v.setTextViewText(cells[i],k.shortLabel()+"\n"+PrayerTimes.time(times.get(k),p.city().zone));v.setTextColor(cells[i],selected?accent:ink);}
       long remaining=next.map(n->Math.max(0,Duration.between(now,n.instant).toMillis())).orElse(0L);
       v.setChronometer(R.id.widget_countdown,SystemClock.elapsedRealtime()+remaining,"تا وقت بعدی  %s",remaining>0L);
       v.setChronometerCountDown(R.id.widget_countdown,true);
       v.setTextColor(R.id.widget_countdown,muted);
       v.setTextViewText(R.id.widget_status,p.enabled().isEmpty()?"یادآوری خاموش":!PrayerAlarm.notificationAllowed(c)?"مجوز اعلان لازم است":PrayerAlarm.exactAllowed(c)?"یادآوری فعال • دقیق":"یادآوری فعال • تقریبی");
       v.setTextColor(R.id.widget_status,muted);
       v.setTextColor(R.id.widget_calendar,ink);v.setTextColor(R.id.widget_settings,ink);
       v.setOnClickPendingIntent(R.id.widget_calendar,open(c,id,false));
       v.setOnClickPendingIntent(R.id.widget_settings,open(c,id,true));
     }
   }
   v.setOnClickPendingIntent(R.id.widget_root,open(c,id,full));m.updateAppWidget(id,v);
 }
}
