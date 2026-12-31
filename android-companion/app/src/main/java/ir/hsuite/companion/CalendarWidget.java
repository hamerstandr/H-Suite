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
 static final String REFRESH_ONE="ir.hsuite.companion.CALENDAR_WIDGET_REFRESH_ONE";
 static final String CLOCK_REFRESH="ir.hsuite.companion.CALENDAR_CLOCK_REFRESH";
 static final String REFRESH="ir.hsuite.companion.CALENDAR_WIDGET_REFRESH";
 static final Class<?>[] PROVIDERS={CalendarWidget.class,CalendarPrayerWidget.class,CalendarOccasionWidget.class};
 @Override public void onUpdate(Context c,AppWidgetManager manager,int[] ids){for(int id:ids)update(c,manager,id);scheduleRefresh(c);scheduleClockRefresh(c);}
 @Override public void onDisabled(Context c){scheduleRefresh(c);scheduleClockRefresh(c);}
 @Override public void onDeleted(Context c,int[] ids){WidgetStylePrefs prefs=new WidgetStylePrefs(c);for(int id:ids)prefs.remove(id);scheduleRefresh(c);scheduleClockRefresh(c);}
 @Override public void onAppWidgetOptionsChanged(Context c,AppWidgetManager manager,int id,android.os.Bundle options){update(c,manager,id);scheduleClockRefresh(c);}
 static void updateAll(Context c){
   AppWidgetManager m=AppWidgetManager.getInstance(c);
   for(Class<?> type:PROVIDERS)for(int id:m.getAppWidgetIds(new ComponentName(c,type)))update(c,m,id);scheduleRefresh(c);scheduleClockRefresh(c);
 }
 // A single non-wakeup minute alarm only for widgets requesting independent formatting.
 // Never wakes a sleeping device or uses a foreground service. If the existing exact-alarm
 // permission is absent, retain the native live clock rather than show stale bitmap time.
 static void scheduleClockRefresh(Context c){
   AppWidgetManager m=AppWidgetManager.getInstance(c);AlarmManager alarm=c.getSystemService(AlarmManager.class);
   PendingIntent tick=PendingIntent.getBroadcast(c,641,new Intent(c,PrayerAlarm.class).setAction(CLOCK_REFRESH),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
   alarm.cancel(tick);boolean needed=false;WidgetStylePrefs prefs=new WidgetStylePrefs(c);
   for(Class<?> type:new Class<?>[]{CalendarWidget.class,CalendarPrayerWidget.class})for(int id:m.getAppWidgetIds(new ComponentName(c,type)))needed|=WidgetClockText.needsIndependentClock(prefs.get(id));
   if(!needed||!PrayerAlarm.exactAllowed(c)){tick.cancel();return;}
   try{alarm.setExact(AlarmManager.RTC,WidgetClockText.nextMinute(System.currentTimeMillis()),tick);}catch(SecurityException denied){tick.cancel();}
 }
 static void refreshIndependentClocks(Context c){
   AppWidgetManager m=AppWidgetManager.getInstance(c);WidgetStylePrefs prefs=new WidgetStylePrefs(c);
   for(Class<?> type:new Class<?>[]{CalendarWidget.class,CalendarPrayerWidget.class})for(int id:m.getAppWidgetIds(new ComponentName(c,type)))if(WidgetClockText.needsIndependentClock(prefs.get(id)))update(c,m,id);
   scheduleClockRefresh(c);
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
   Instant next=p.nextPrayerDisplay(now).map(n->n.instant).orElse(midnight);
   long when=(next.isBefore(midnight)?next:midnight).toEpochMilli()+1000;
   alarms.set(AlarmManager.RTC,when,refresh);
 }
 static boolean refreshOne(Context c,int id){
   AppWidgetManager m=AppWidgetManager.getInstance(c);AppWidgetProviderInfo info=m.getAppWidgetInfo(id);
   if(id<=0||info==null||!c.getPackageName().equals(info.provider.getPackageName()))return false;
   boolean owned=false;for(Class<?> type:PROVIDERS)owned|=type.getName().equals(info.provider.getClassName());
   if(!owned)return false;update(c,m,id);scheduleRefresh(c);scheduleClockRefresh(c);return true;
 }
 private static PendingIntent refreshAction(Context c,int id){
   return PendingIntent.getBroadcast(c,800000+id,new Intent(c,PrayerAlarm.class).setAction(REFRESH_ONE).putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,id),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
 }
 private static PendingIntent open(Context c,int id,boolean prayers){
   return PendingIntent.getActivity(c,100000+id*2+(prayers?1:0),new Intent(c,CalendarActivity.class)
      .putExtra("prayers",prayers),PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE);
 }
 static void update(Context c,AppWidgetManager m,int id){
   AppWidgetProviderInfo info=m.getAppWidgetInfo(id);
   if(info==null)return;
   boolean full=info.provider.getClassName().equals(CalendarPrayerWidget.class.getName());
   boolean occasionOnly=info.provider.getClassName().equals(CalendarOccasionWidget.class.getName());
   CalendarPrefs p=new CalendarPrefs(c);LocalDate today=full?LocalDate.now(p.city().zone):LocalCalendar.today();
   LocalCalendar.Date d=LocalCalendar.fromGregorian(today);
   boolean light=c.getSharedPreferences("MainActivity",Context.MODE_PRIVATE).getBoolean("light",false);
   WidgetStyle style=new WidgetStylePrefs(c).get(id);WidgetStyle.Colors colors=style.colors(light);int ink=colors.ink,muted=colors.muted,accent=colors.accent;
   int height=m.getAppWidgetOptions(id).getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_HEIGHT,206);
   int width=m.getAppWidgetOptions(id).getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_WIDTH,full?290:140);
   style=style.fit(full,height,width);
   boolean compact=full&&style.compactPrayer(height);
   RemoteViews v=new RemoteViews(c.getPackageName(),layout(full,compact,occasionOnly,style.font));
   v.setInt(R.id.widget_root,"setBackgroundResource",background(style,light));
   v.setTextColor(R.id.widget_settings,ink);v.setOnClickPendingIntent(R.id.widget_settings,configure(c,id));
   if(!full){v.setViewVisibility(R.id.widget_occasion,occasionOnly||style.showSecondary(false,height)?android.view.View.VISIBLE:android.view.View.GONE);v.setTextViewTextSize(R.id.widget_date,android.util.TypedValue.COMPLEX_UNIT_SP,style.dateSize(false,false,occasionOnly));v.setViewVisibility(R.id.widget_prayer,style.showSecondary(occasionOnly,height)?android.view.View.VISIBLE:android.view.View.GONE);}

   v.setTextViewText(R.id.widget_date,d.label());v.setTextColor(R.id.widget_date,ink);
   v.setTextViewTextSize(R.id.widget_occasion,android.util.TypedValue.COMPLEX_UNIT_SP,style.detailSize(full,compact,occasionOnly));
   v.setTextViewTextSize(R.id.widget_prayer,android.util.TypedValue.COMPLEX_UNIT_SP,style.detailSize(full,compact,occasionOnly));
   List<OccasionTable.Item> events=new OccasionTable(c).forDate(d);
   String occasion=events.isEmpty()?"":events.get(0).title;
   v.setTextViewText(R.id.widget_occasion,full?(occasion.isEmpty()?"":occasion):"↻ امروز"+(occasion.isEmpty()?"":" · "+occasion));v.setTextColor(R.id.widget_occasion,muted);
   if(!full){v.setOnClickPendingIntent(R.id.widget_date,refreshAction(c,id));v.setContentDescription(R.id.widget_occasion,"تازه‌سازی ابزارک"+(occasion.isEmpty()?"":"؛ "+occasion));v.setOnClickPendingIntent(R.id.widget_occasion,refreshAction(c,id));}

   if(occasionOnly){
     int count=0;try{count=p.entries(today).size();}catch(IllegalStateException ignored){}
     v.setTextViewText(R.id.widget_prayer,count==0?"بدون یادداشت شخصی":LocalCalendar.fa(count)+" رویداد شخصی");v.setTextColor(R.id.widget_prayer,accent);
   }else{
     Instant now=Instant.now();
     Optional<PrayerTimes.Next> next=p.nextPrayerDisplay(now);final WidgetStyle styleForPrayer=style;
     v.setTextViewText(R.id.widget_prayer,next.map(n->styleForPrayer.prayerText(n.prayer.label,PrayerTimes.time(n.instant,p.city().zone),"  ")+"  •  "+p.city().name+" • "+(p.prayerIsOfficialAt(n.instant,n.prayer)?"رسمی":"تقریبی")).orElse(p.city().name+" • اوقات شرعی"));
     v.setTextColor(R.id.widget_prayer,accent);
     String zone=full?p.city().zone.getId():LocalCalendar.IRAN.getId();
     v.removeAllViews(R.id.widget_clock_slot);
     boolean analog=style.analog(android.os.Build.VERSION.SDK_INT);
     boolean independent=WidgetClockText.needsIndependentClock(style)&&PrayerAlarm.exactAllowed(c);
     if(android.os.Build.VERSION.SDK_INT>=31&&analog){
       RemoteViews clock=new RemoteViews(c.getPackageName(),R.layout.widget_clock_analog);
       int size=style.analogDp(full,compact,height);
       clock.setString(R.id.widget_analog_clock,"setTimeZone",zone);
       clock.setViewLayoutWidth(R.id.widget_analog_clock,size,android.util.TypedValue.COMPLEX_UNIT_DIP);
       clock.setViewLayoutHeight(R.id.widget_analog_clock,size,android.util.TypedValue.COMPLEX_UNIT_DIP);
       int script=style.numeralScript(java.util.Locale.getDefault().getLanguage());
       RemoteViews digital=new RemoteViews(c.getPackageName(),WidgetClockFace.layout(0,script));
       digital.setString(R.id.widget_clock_live,"setTimeZone",zone);digital.setCharSequence(R.id.widget_clock_live,"setFormat12Hour",style.clockFormat());digital.setCharSequence(R.id.widget_clock_live,"setFormat24Hour",style.clockFormat());
       digital.setTextColor(R.id.widget_clock_live,ink);digital.setTextViewTextSize(R.id.widget_clock_live,android.util.TypedValue.COMPLEX_UNIT_SP,style.analogTimeSize(full,compact,width));
       if(independent)v.addStableView(R.id.widget_clock_slot,WidgetClockRenderer.render(c,style,colors,full,compact,height,width,zone,true),3000+script);else v.addStableView(R.id.widget_clock_slot,digital,1000+script);v.addStableView(R.id.widget_clock_slot,clock,1100);
     }else{
       int script=style.numeralScript(java.util.Locale.getDefault().getLanguage());
       int group=style.displayClockGroup(full,compact,height,width);
       RemoteViews clock=new RemoteViews(c.getPackageName(),WidgetClockFace.layout(group,script));
       String format=style.clockFormat(full,compact,height,width);
       CharSequence styled=WidgetClockFace.tint(format,style.clock,colors);
       clock.setString(R.id.widget_clock_live,"setTimeZone",zone);
       clock.setCharSequence(R.id.widget_clock_live,"setFormat12Hour",styled);
       clock.setCharSequence(R.id.widget_clock_live,"setFormat24Hour",styled);
       clock.setTextColor(R.id.widget_clock_live,style.vividClock()?accent:ink);
       clock.setTextViewTextSize(R.id.widget_clock_live,android.util.TypedValue.COMPLEX_UNIT_SP,style.clockSize(full,compact,height,width));
       int decoration=WidgetClockFace.decoration(style.clock,group==5,colors);if(decoration!=0)clock.setInt(R.id.widget_clock_live,"setBackgroundResource",decoration);
       if(independent){RemoteViews rendered=WidgetClockRenderer.render(c,style,colors,full,compact,height,width,zone,false);if(android.os.Build.VERSION.SDK_INT>=31)v.addStableView(R.id.widget_clock_slot,rendered,4000+group*3+script);else v.addView(R.id.widget_clock_slot,rendered);}else if(android.os.Build.VERSION.SDK_INT>=31)v.addStableView(R.id.widget_clock_slot,clock,2000+group*3+script);else v.addView(R.id.widget_clock_slot,clock);
     }
     if(full){
       v.setTextViewTextSize(R.id.widget_date,android.util.TypedValue.COMPLEX_UNIT_SP,style.dateSize(true,compact,false));
       v.setViewVisibility(R.id.widget_occasion,compact||occasion.isEmpty()?android.view.View.GONE:android.view.View.VISIBLE);
       v.setViewVisibility(R.id.widget_status,compact?android.view.View.GONE:android.view.View.VISIBLE);
       v.setInt(R.id.widget_prayer_grid,"setBackgroundResource",WidgetPrayerFrame.group(style,light));
       v.setViewVisibility(R.id.widget_prayer_grid,style.showPrayerGrid()?android.view.View.VISIBLE:android.view.View.GONE);
       int pad=style.groupPrayerFrame()?Math.round(2*c.getResources().getDisplayMetrics().density):0;v.setViewPadding(R.id.widget_prayer_grid,pad,pad,pad,pad);
       int[] cells={R.id.widget_fajr,R.id.widget_sunrise,R.id.widget_noon,R.id.widget_sunset,R.id.widget_maghrib,R.id.widget_midnight};
       PrayerTimes.Prayer[] kinds=PrayerTimes.DISPLAY;
       Map<PrayerTimes.Prayer,Instant> times=p.prayerTimes(LocalDate.now(p.city().zone));
       for(int i=0;i<cells.length;i++){PrayerTimes.Prayer k=kinds[i];boolean selected=next.map(n->n.prayer==k).orElse(false);
         v.setTextViewText(cells[i],style.prayerText(k.shortLabel(),PrayerTimes.time(times.get(k),p.city().zone),"\n"));v.setViewVisibility(cells[i],style.showPrayerGrid()?android.view.View.VISIBLE:android.view.View.GONE);v.setInt(cells[i],"setBackgroundResource",WidgetPrayerFrame.cell(style,light,selected));v.setTextColor(cells[i],selected?accent:ink);v.setTextViewTextSize(cells[i],android.util.TypedValue.COMPLEX_UNIT_SP,style.cellSize(width));}
       long remaining=next.map(n->Math.max(0,Duration.between(now,n.instant).toMillis())).orElse(0L);
       v.setChronometer(R.id.widget_countdown,SystemClock.elapsedRealtime()+remaining,"تا وقت بعدی  %s",remaining>0L);
       v.setChronometerCountDown(R.id.widget_countdown,true);
       v.setTextColor(R.id.widget_countdown,muted);
       v.setTextViewTextSize(R.id.widget_countdown,android.util.TypedValue.COMPLEX_UNIT_SP,style.supportingSize(compact));
       v.setTextViewTextSize(R.id.widget_status,android.util.TypedValue.COMPLEX_UNIT_SP,style.supportingSize(compact));
       v.setTextViewTextSize(R.id.widget_calendar,android.util.TypedValue.COMPLEX_UNIT_SP,style.supportingSize(compact));
       v.setTextViewTextSize(R.id.widget_settings,android.util.TypedValue.COMPLEX_UNIT_SP,style.supportingSize(compact));
       v.setTextViewText(R.id.widget_status,p.enabled().isEmpty()?"یادآوری خاموش":!PrayerAlarm.notificationAllowed(c)?"مجوز اعلان لازم است":PrayerAlarm.exactAllowed(c)?"یادآوری فعال • دقیق":"یادآوری فعال • تقریبی");
       v.setTextColor(R.id.widget_status,muted);
       v.setTextColor(R.id.widget_calendar,ink);v.setTextColor(R.id.widget_settings,ink);v.setTextColor(R.id.widget_today,ink);v.setTextViewTextSize(R.id.widget_today,android.util.TypedValue.COMPLEX_UNIT_SP,style.supportingSize(compact));v.setOnClickPendingIntent(R.id.widget_today,refreshAction(c,id));v.setContentDescription(R.id.widget_today,"امروز؛ تازه‌سازی ابزارک");
       v.setOnClickPendingIntent(R.id.widget_calendar,open(c,id,false));
       v.setOnClickPendingIntent(R.id.widget_settings,configure(c,id));
     }
   }
   v.setOnClickPendingIntent(R.id.widget_root,open(c,id,full));m.updateAppWidget(id,v);
 }
 private static PendingIntent configure(Context c,int id){Intent intent=new Intent(c,WidgetConfigActivity.class).setAction(AppWidgetManager.ACTION_APPWIDGET_CONFIGURE).putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,id);return PendingIntent.getActivity(c,700000+id,intent,PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE);}
 private static final int[][] BACKGROUNDS={{R.drawable.calendar_widget_glass,R.drawable.calendar_widget_glass_opacity_1,R.drawable.calendar_widget_glass_opacity_2,R.drawable.calendar_widget_glass_opacity_3},{R.drawable.calendar_widget_glass_light,R.drawable.calendar_widget_glass_light_opacity_1,R.drawable.calendar_widget_glass_light_opacity_2,R.drawable.calendar_widget_glass_light_opacity_3},{R.drawable.calendar_widget_blue,R.drawable.calendar_widget_blue_opacity_1,R.drawable.calendar_widget_blue_opacity_2,R.drawable.calendar_widget_blue_opacity_3},{R.drawable.calendar_widget_plum,R.drawable.calendar_widget_plum_opacity_1,R.drawable.calendar_widget_plum_opacity_2,R.drawable.calendar_widget_plum_opacity_3},{R.drawable.calendar_widget_amber,R.drawable.calendar_widget_amber_opacity_1,R.drawable.calendar_widget_amber_opacity_2,R.drawable.calendar_widget_amber_opacity_3},{R.drawable.calendar_widget_sky,R.drawable.calendar_widget_sky_opacity_1,R.drawable.calendar_widget_sky_opacity_2,R.drawable.calendar_widget_sky_opacity_3},{R.drawable.calendar_widget_rose,R.drawable.calendar_widget_rose_opacity_1,R.drawable.calendar_widget_rose_opacity_2,R.drawable.calendar_widget_rose_opacity_3}};
 static int background(WidgetStyle style,boolean light){return BACKGROUNDS[style.palette==0?(light?1:0):style.palette+1][style.opacity];}
 private static int layout(boolean full,boolean compact,boolean occasion,int font){
   int[] choices=full?(compact?new int[]{R.layout.calendar_widget_prayer_compact,R.layout.calendar_widget_prayer_compact_vazirmatn,R.layout.calendar_widget_prayer_compact_estedad,R.layout.calendar_widget_prayer_compact_notonaskharabic}:new int[]{R.layout.calendar_widget_prayer,R.layout.calendar_widget_prayer_vazirmatn,R.layout.calendar_widget_prayer_estedad,R.layout.calendar_widget_prayer_notonaskharabic}):occasion?new int[]{R.layout.calendar_widget_occasion,R.layout.calendar_widget_occasion_vazirmatn,R.layout.calendar_widget_occasion_estedad,R.layout.calendar_widget_occasion_notonaskharabic}:new int[]{R.layout.calendar_widget,R.layout.calendar_widget_vazirmatn,R.layout.calendar_widget_estedad,R.layout.calendar_widget_notonaskharabic};return choices[font];
 }

}
