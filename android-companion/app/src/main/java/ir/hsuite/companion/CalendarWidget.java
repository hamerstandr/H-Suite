package ir.hsuite.companion;
import android.app.PendingIntent;
import android.appwidget.*;
import android.content.*;
import android.widget.RemoteViews;
import java.time.*;
import java.util.*;

public final class CalendarWidget extends AppWidgetProvider {
 @Override public void onUpdate(Context c,AppWidgetManager manager,int[] ids){for(int id:ids)update(c,manager,id);}
 static void updateAll(Context c){AppWidgetManager manager=AppWidgetManager.getInstance(c);for(int id:manager.getAppWidgetIds(new ComponentName(c,CalendarWidget.class)))update(c,manager,id);}
 private static void update(Context c,AppWidgetManager m,int id){
   CalendarPrefs p=new CalendarPrefs(c);LocalCalendar.Date d=LocalCalendar.fromGregorian(LocalCalendar.today());
   RemoteViews v=new RemoteViews(c.getPackageName(),R.layout.calendar_widget);
   v.setTextViewText(R.id.widget_date,d.label());
   List<OccasionTable.Item> events=new OccasionTable(c).forDate(d);
   v.setTextViewText(R.id.widget_occasion,events.isEmpty()?"تقویم مستقل فارسی":events.get(0).title);
   Optional<PrayerTimes.Next> next=PrayerTimes.next(Instant.now(),p.city(),p.method(),EnumSet.allOf(PrayerTimes.Prayer.class));
   v.setTextViewText(R.id.widget_prayer,next.map(n->n.prayer.label+" "+PrayerTimes.time(n.instant)+" · "+p.city().name).orElse(p.city().name+" · اوقات شرعی"));
   PendingIntent open=PendingIntent.getActivity(c,617,new Intent(c,CalendarActivity.class),PendingIntent.FLAG_UPDATE_CURRENT|PendingIntent.FLAG_IMMUTABLE);
   v.setOnClickPendingIntent(R.id.widget_root,open);m.updateAppWidget(id,v);
 }
}
