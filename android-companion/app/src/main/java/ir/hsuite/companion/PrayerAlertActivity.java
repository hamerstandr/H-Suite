package ir.hsuite.companion;

import android.app.Activity;
import android.app.NotificationManager;
import android.content.Intent;
import android.content.res.ColorStateList;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import java.time.*;
import java.util.Map;

/** Dedicated local reminder screen with original offline WebP artwork. */
public final class PrayerAlertActivity extends Activity {
 private int ink,muted,accent,base,card,border;private boolean light;
 private int dp(float v){return Math.round(v*getResources().getDisplayMetrics().density);}
 private GradientDrawable glass(int a,int b,int line,int radius){
   GradientDrawable d=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{a,b});
   d.setCornerRadius(dp(radius));d.setStroke(dp(1),line);return d;
 }
 private TextView label(String text,int size,int color,boolean bold){
   TextView v=new TextView(this);v.setText(text);v.setTextSize(size);v.setTextColor(color);
   v.setGravity(Gravity.CENTER);v.setPadding(dp(4),dp(5),dp(4),dp(5));if(bold)v.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);return v;
 }
 private LinearLayout vertical(){LinearLayout l=new LinearLayout(this);l.setOrientation(LinearLayout.VERTICAL);return l;}
 private void add(LinearLayout l,View v){l.addView(v,new LinearLayout.LayoutParams(-1,-2));}
 private Button button(String title,boolean primary,Runnable run){
   Button b=new Button(this);b.setText(title);b.setAllCaps(false);b.setTextSize(16);b.setTextColor(primary?(light?Color.WHITE:0xff073630):ink);
   b.setMinHeight(dp(52));b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x3379d8ca),
      glass(primary?accent:card,primary?accent:base,primary?accent:border,18),null));
   b.setOnClickListener(v->run.run());return b;
 }
 @Override public void onCreate(Bundle state){
   super.onCreate(state);render();
 }
 @Override protected void onNewIntent(Intent intent){super.onNewIntent(intent);setIntent(intent);render();}
 private void render(){
   CalendarPrefs prefs=new CalendarPrefs(this);Intent intent=getIntent();
   PrayerTimes.Prayer prayer;try{prayer=PrayerTimes.Prayer.valueOf(intent.getStringExtra("prayer"));}catch(RuntimeException ex){finish();return;}
   long when=intent.getLongExtra("when",0);boolean preview=intent.getBooleanExtra("preview",false);
   if(!preview&&!PrayerAlarm.timely(when,System.currentTimeMillis())){startActivity(new Intent(this,CalendarActivity.class).putExtra("prayers",true));finish();return;}
   if(!preview&&prayer.audioPrayer()){if(android.os.Build.VERSION.SDK_INT>=27){setShowWhenLocked(true);setTurnScreenOn(true);}else getWindow().addFlags(WindowManager.LayoutParams.FLAG_SHOW_WHEN_LOCKED|WindowManager.LayoutParams.FLAG_TURN_SCREEN_ON);}
   PrayerTimes.City city=prefs.city();ZoneId zone=city.zone;
   String cityName=intent.getStringExtra("city");if(cityName==null||cityName.isEmpty())cityName=city.name;
   try{String z=intent.getStringExtra("zone");if(z!=null)zone=ZoneId.of(z);}catch(RuntimeException ignored){}
   light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);
   base=light?0xffedf6f3:0xff102a37;card=light?0xfffcffff:0xff193c49;ink=light?0xff143c39:0xfff4fffa;muted=light?0xff42635e:0xffb8d9d1;accent=light?0xff087366:0xff87e2cb;border=light?0xffb2d9cf:0xff42736f;
   ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);scroll.setBackground(glass(base,light?0xffd7e9e3:0xff102338,border,0));
   LinearLayout content=vertical();content.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);content.setPadding(dp(16),dp(12),dp(16),dp(20));scroll.addView(content,new ScrollView.LayoutParams(-1,-2));
   add(content,label(preview?"پیش‌نمایش اوقات شرعی":prayer.audioPrayer()?"وقت نماز فرا رسیده است":"یادآوری اوقات شرعی",15,accent,true));
   boolean night=prayer==PrayerTimes.Prayer.ISHA||prayer==PrayerTimes.Prayer.MAGHRIB||prayer==PrayerTimes.Prayer.MIDNIGHT;
   ImageView art=new ImageView(this);
   art.setImageResource(night?R.drawable.prayer_landscape_night:R.drawable.prayer_landscape_day);
   art.setScaleType(ImageView.ScaleType.CENTER_CROP);
   art.setBackground(glass(card,card,border,20));art.setClipToOutline(true);
   art.setContentDescription(night?"تصویرسازی شب در باغ ایرانی، ماه و گنبد فیروزه‌ای":"تصویرسازی آسمان روز در باغ ایرانی و گنبد فیروزه‌ای");
   int artHeight=Math.max(126,Math.min(220,Math.round(Math.max(1,getResources().getConfiguration().screenWidthDp-32)*(156f/360f))));
   content.addView(art,new LinearLayout.LayoutParams(-1,dp(artHeight)));
   LinearLayout panel=vertical();panel.setPadding(dp(12),dp(10),dp(12),dp(12));panel.setBackground(glass(card,base,border,24));add(content,panel);
   add(panel,label(cityName+" • "+LocalCalendar.fromGregorian(Instant.ofEpochMilli(when).atZone(zone).toLocalDate()).label(),14,muted,false));
   TextView name=label(prayer.label,27,accent,true);add(panel,name);
   add(panel,label(PrayerTimes.time(Instant.ofEpochMilli(when),zone),43,ink,true));
   if(prayer.audioPrayer())add(panel,label("حَیَّ عَلَی الصَّلَاة",22,accent,true));
   if(city.name.equals(cityName)&&city.zone.equals(zone)){
     Map<PrayerTimes.Prayer,Instant> times=prefs.prayerTimes(Instant.ofEpochMilli(when).atZone(zone).toLocalDate());
     LinearLayout row=new LinearLayout(this);row.setGravity(Gravity.CENTER);row.setOrientation(LinearLayout.HORIZONTAL);
     for(PrayerTimes.Prayer p:new PrayerTimes.Prayer[]{PrayerTimes.Prayer.FAJR,PrayerTimes.Prayer.DHUHR,PrayerTimes.Prayer.MAGHRIB}){
       LinearLayout cell=vertical();cell.setPadding(dp(2),dp(5),dp(2),dp(5));if(p==prayer)cell.setBackground(glass(card,base,accent,12));
       add(cell,label(p.shortLabel(),13,p==prayer?accent:muted,true));add(cell,label(PrayerTimes.time(times.get(p),zone),17,ink,true));row.addView(cell,new LinearLayout.LayoutParams(0,-2,1));
     }add(panel,row);
   }
   String captured=intent.getStringExtra("prayerSource");
   if(!preview&&captured!=null&&!captured.isEmpty())add(panel,label("منبع زمان این اعلان: "+captured,12,muted,true));
   add(panel,label(city.name.equals(cityName)&&city.zone.equals(zone)?prefs.prayerSourceLabel(Instant.ofEpochMilli(when).atZone(zone).toLocalDate()):"زمان ثبت‌شده در اعلان • مکان قبلی",12,muted,false));
   if(!preview)add(content,button("توقف صدا و بستن",true,()->{stopService(new Intent(this,PrayerAudioService.class));getSystemService(NotificationManager.class).cancel(615+prayer.ordinal());finish();}));
   add(content,button(preview?"بستن پیش‌نمایش":"نمایش اوقات شرعی",preview,()->{
     if(!preview)startActivity(new Intent(this,CalendarActivity.class).putExtra("prayers",true));finish();
   }));
   if(android.os.Build.VERSION.SDK_INT>=30)scroll.setOnApplyWindowInsetsListener((v,i)->{InsetsCompat.apply(scroll,i);return i;});else scroll.setFitsSystemWindows(true);
   setContentView(scroll);scroll.requestApplyInsets();
 }
 private static final class InsetsCompat {
   static void apply(View v,WindowInsets i){if(android.os.Build.VERSION.SDK_INT<30)return;android.graphics.Insets a=i.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());v.setPadding(a.left,a.top,a.right,a.bottom);}
 }
}
