package ir.hsuite.companion;
import android.app.*;
import android.appwidget.*;
import android.content.*;
import android.graphics.Typeface;
import android.graphics.drawable.Icon;
import android.content.res.ColorStateList;
import android.graphics.drawable.RippleDrawable;
import java.time.*;
import java.util.*;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.view.*;
import android.widget.*;

/** Standard Android widget configuration flow: only IDs belonging to this package. */
public final class WidgetConfigActivity extends Activity {
 private int id;private WidgetStyle value;private TextView previewDate,previewClock,previewDetail;private LinearLayout preview;
 private boolean light,occasionPreview,prayerPreview;private int[] clockIds;private Spinner colors,fonts,sizes,clocks;private Switch compact;private AnalogClock analogPreview;
 private int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 @Override public void onCreate(Bundle state){light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);super.onCreate(state);setResult(RESULT_CANCELED);
  id=getIntent().getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,AppWidgetManager.INVALID_APPWIDGET_ID);if(id<=0||!owned()){finish();return;}
  light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);value=new WidgetStylePrefs(this).get(id);if(state!=null)value=new WidgetStyle(state.getInt("palette",value.palette),state.getInt("font",value.font),state.getBoolean("dense",value.dense),state.getInt("size",value.size),state.getInt("clock",value.clock));
  ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);LinearLayout page=new LinearLayout(this);page.setOrientation(LinearLayout.VERTICAL);page.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);page.setPadding(dp(20),dp(20),dp(20),dp(24));page.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{light?0xffedf6f4:0xff101e32,light?0xffd9e8ef:0xff183b46}));scroll.addView(page,new ScrollView.LayoutParams(-1,-2));
  int ink=light?0xff17334c:0xfff3f9ff;int muted=light?0xff4a6573:0xffc7dbe2;
  AppWidgetProviderInfo info=AppWidgetManager.getInstance(this).getAppWidgetInfo(id);
  String type=info.provider.getClassName();boolean prayer=type.equals(CalendarPrayerWidget.class.getName()),occasion=type.equals(CalendarOccasionWidget.class.getName());
  TextView title=text(page,prayer?"ظاهر ابزارک اوقات شرعی":occasion?"ظاهر ابزارک مناسبت‌ها":"ظاهر ابزارک ساعت و تاریخ",23,ink,true);title.setPadding(0,0,0,dp(6));text(page,"تغییرها با ذخیره فقط روی همین ابزارک اعمال می‌شوند.",13,muted,false);
  preview=new LinearLayout(this);preview.setOrientation(LinearLayout.VERTICAL);preview.setGravity(Gravity.CENTER);preview.setPadding(dp(14),dp(12),dp(14),dp(12));LinearLayout.LayoutParams pv=new LinearLayout.LayoutParams(-1,-2);pv.setMargins(0,dp(16),0,dp(16));page.addView(preview,pv);
  CalendarPrefs prefs=new CalendarPrefs(this);LocalDate today=prayer?LocalDate.now(prefs.city().zone):LocalCalendar.today();
  LocalCalendar.Date jalali=LocalCalendar.fromGregorian(today);
  previewDate=text(preview,jalali.label(),17,ink,true);
  if(occasion){
    List<OccasionTable.Item> events=new OccasionTable(this).forDate(jalali);
    previewClock=text(preview,events.isEmpty()?"امروز":events.get(0).title,22,ink,true);
    int count=0;try{count=prefs.entries(today).size();}catch(IllegalStateException ignored){}
    previewDetail=text(preview,count==0?"بدون یادداشت شخصی":LocalCalendar.fa(count)+" رویداد شخصی",14,ink,true);
  }else {
    ZoneId zone=prayer?prefs.city().zone:LocalCalendar.IRAN;
    TextClock nativeClock=new TextClock(this);nativeClock.setTimeZone(zone.getId());nativeClock.setTextSize(36);nativeClock.setTextColor(ink);nativeClock.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);preview.addView(nativeClock,new LinearLayout.LayoutParams(-1,-2));previewClock=nativeClock;
    if(android.os.Build.VERSION.SDK_INT>=31){
      analogPreview=new AnalogClock(this);analogPreview.setDial(Icon.createWithResource(this,R.drawable.widget_clock_dial));analogPreview.setHourHand(Icon.createWithResource(this,R.drawable.widget_clock_hour));analogPreview.setMinuteHand(Icon.createWithResource(this,R.drawable.widget_clock_minute));analogPreview.setTimeZone(zone.getId());
      LinearLayout.LayoutParams clockParams=new LinearLayout.LayoutParams(dp(66),dp(66));clockParams.gravity=Gravity.CENTER;preview.addView(analogPreview,clockParams);
    }
    previewDetail=text(preview,prefs.nextPrayerDisplay(Instant.now()).map(n->n.prayer.shortLabel()+"  "+PrayerTimes.time(n.instant,prefs.city().zone)).orElse("اوقات شرعی "+prefs.city().name),14,ink,true);
  }
  for(TextView t:new TextView[]{previewDate,previewClock,previewDetail})t.setGravity(Gravity.CENTER);occasionPreview=occasion;prayerPreview=prayer;
  text(page,"پیش‌نمایش زندهٔ رنگ و فونت",12,muted,true);
  LinearLayout appearance=section(page);text(appearance,"رنگ و فونت",18,ink,true);text(appearance,"ترکیب رنگی و قلم را از روی پیش‌نمایش انتخاب کنید.",12,muted,false);
  colors=spinner(appearance,WidgetStyle.PALETTES,value.palette);fonts=spinner(appearance,WidgetStyle.FONTS,value.font);
  LinearLayout layout=section(page);text(layout,"چینش و اندازه",18,ink,true);text(layout,"اندازهٔ محتوا",13,ink,true);sizes=spinner(layout,WidgetStyle.SIZES,value.size);text(layout,"اندازهٔ واقعی ابزارک را با نگه‌داشتن آن در صفحهٔ اصلی تغییر دهید؛ محتوا خود را با فضای موجود هماهنگ می‌کند.",12,muted,false);
  if(!occasion){text(layout,"سبک ساعت",13,ink,true);clockIds=WidgetStyle.availableClockIds(android.os.Build.VERSION.SDK_INT);String[] available=new String[clockIds.length];int selected=0;for(int i=0;i<clockIds.length;i++){available[i]=WidgetStyle.CLOCKS[clockIds[i]];if(value.clock==clockIds[i])selected=i;}clocks=spinner(layout,available,selected);text(layout,"ساعت قفل‌صفحه‌ای با اعداد درشت و کشیده نمایش داده می‌شود. در ابزارک کوچک، اندازهٔ ساعت و متن با فضای واقعی هماهنگ می‌شود.",12,muted,false);}
  compact=new Switch(this);compact.setText("چینش فشرده");compact.setTextColor(ink);compact.setChecked(value.dense);compact.setMinHeight(dp(48));layout.addView(compact);text(layout,"تنظیم فشرده، جزئیات غیرضروری را کم می‌کند.",12,muted,false);
  AdapterView.OnItemSelectedListener changed=new AdapterView.OnItemSelectedListener(){@Override public void onItemSelected(AdapterView<?> p,View v,int position,long row){refresh();}@Override public void onNothingSelected(AdapterView<?> p){}};colors.setOnItemSelectedListener(changed);fonts.setOnItemSelectedListener(changed);sizes.setOnItemSelectedListener(changed);if(clocks!=null)clocks.setOnItemSelectedListener(changed);compact.setOnCheckedChangeListener((b,c)->refresh());
  Button save=action(page,"ذخیرهٔ ظاهر",true);save.setOnClickListener(v->{if(!owned()){finish();return;}refresh();new WidgetStylePrefs(this).save(id,value);CalendarWidget.update(this,AppWidgetManager.getInstance(this),id);setResult(RESULT_OK,new Intent().putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,id));finish();});
  Button reset=action(page,"بازگشت به پیش‌فرض",false);reset.setOnClickListener(v->{colors.setSelection(0);fonts.setSelection(1);sizes.setSelection(1);if(clocks!=null)clocks.setSelection(0);compact.setChecked(false);refresh();});
  Button close=action(page,"لغو",false);close.setOnClickListener(v->finish());
  if(android.os.Build.VERSION.SDK_INT>=30)scroll.setOnApplyWindowInsetsListener((view,insets)->{android.graphics.Insets bars=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());view.setPadding(bars.left,bars.top,bars.right,bars.bottom);return insets;});else scroll.setFitsSystemWindows(true);setContentView(scroll);scroll.requestApplyInsets();refresh();
 }
 private boolean owned(){AppWidgetProviderInfo info=AppWidgetManager.getInstance(this).getAppWidgetInfo(id);if(info==null||!getPackageName().equals(info.provider.getPackageName()))return false;for(Class<?> provider:CalendarWidget.PROVIDERS)if(provider.getName().equals(info.provider.getClassName()))return true;return false;}
 private TextView text(LinearLayout parent,String value,int sp,int color,boolean bold){TextView t=new TextView(this);t.setText(value);t.setTextSize(sp);t.setTextColor(color);if(bold)t.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);parent.addView(t,new LinearLayout.LayoutParams(-1,-2));return t;}
 private GradientDrawable glass(int top,int bottom,int border,int radius){GradientDrawable drawable=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{top,bottom});drawable.setCornerRadius(dp(radius));drawable.setStroke(dp(1),border);return drawable;}
 private LinearLayout section(LinearLayout page){LinearLayout v=new LinearLayout(this);v.setOrientation(LinearLayout.VERTICAL);v.setPadding(dp(12),dp(10),dp(12),dp(10));v.setBackground(glass(light?0xfff8fcfd:0xff233e50,light?0xffe3edf1:0xff162b3f,light?0xffb3cdd4:0xff486d7c,16));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(8),0,dp(8));page.addView(v,p);return v;}
 private Button action(LinearLayout page,String title,boolean primary){Button b=new Button(this);b.setText(title);b.setAllCaps(false);b.setTextSize(14);b.setTextColor(primary?(light?0xffffffff:0xff10323c):(light?0xff17334c:0xfff3f9ff));b.setMinHeight(dp(48));b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x336fdbc8),primary?glass(light?0xff087366:0xff87e2cb,light?0xff08645c:0xff72e0ce,light?0xff087366:0xff87e2cb,12):glass(light?0xfff9fcfd:0xff284452,light?0xffe3eef2:0xff1b3446,light?0xffb3cdd4:0xff486d7c,12),null));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(4),0,dp(4));page.addView(b,p);return b;}
 private Spinner spinner(LinearLayout page,String[] options,int selected){Spinner t=new Spinner(this);ArrayAdapter<String> a=new ArrayAdapter<>(this,android.R.layout.simple_spinner_item,options);a.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);t.setAdapter(a);t.setSelection(selected);t.setMinimumHeight(dp(48));t.setContentDescription(options==WidgetStyle.PALETTES?"رنگ‌بندی ابزارک":options==WidgetStyle.FONTS?"فونت ابزارک":options==WidgetStyle.SIZES?"اندازهٔ محتوا":"سبک ساعت");page.addView(t,new LinearLayout.LayoutParams(-1,dp(52)));return t;}
 private void refresh(){if(compact==null||colors==null||fonts==null||sizes==null||preview==null)return;value=new WidgetStyle(colors.getSelectedItemPosition(),fonts.getSelectedItemPosition(),compact.isChecked(),sizes.getSelectedItemPosition(),clocks==null?0:clockIds[Math.max(0,clocks.getSelectedItemPosition())]);WidgetStyle.Colors c=value.colors(light);GradientDrawable shape=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{c.top,c.bottom});shape.setCornerRadius(dp(24));shape.setStroke(dp(1),c.stroke);preview.setBackground(shape);Typeface type=switch(value.font){case 1->getResources().getFont(R.font.vazirmatn);case 2->getResources().getFont(R.font.estedad);case 3->getResources().getFont(R.font.notonaskharabic);default->Typeface.DEFAULT;};for(TextView t:new TextView[]{previewDate,previewClock,previewDetail}){t.setTypeface(type,Typeface.BOLD);t.setTextColor(c.ink);}previewClock.setTextSize(value.fontSize(occasionPreview?(value.dense?17:22):(value.dense?26:36)));previewDate.setTextSize(value.dateSize(prayerPreview,value.dense,occasionPreview));previewDetail.setTextSize(value.detailSize(prayerPreview,value.dense,occasionPreview));previewDetail.setTextColor(c.accent);previewDetail.setVisibility(value.dense?View.GONE:View.VISIBLE);
  if(previewClock instanceof TextClock nativeClock){String format=value.clockFormat(prayerPreview,value.dense,prayerPreview?320:240,320);nativeClock.setMaxLines(value.lockClock()?1:2);nativeClock.setTextDirection(value.lockClock()?View.TEXT_DIRECTION_LTR:View.TEXT_DIRECTION_INHERIT);nativeClock.setTypeface(value.lockClock()?Typeface.create("sans-serif-condensed",Typeface.BOLD):type,Typeface.BOLD);nativeClock.setFormat12Hour(format);nativeClock.setFormat24Hour(format);nativeClock.setTextSize(value.clockSize(prayerPreview,value.dense,prayerPreview?320:240,320));nativeClock.setTextColor(value.vividClock()?c.accent:c.ink);boolean show=value.analog(android.os.Build.VERSION.SDK_INT)&&analogPreview!=null;nativeClock.setVisibility(show?View.GONE:View.VISIBLE);
    if(analogPreview!=null){analogPreview.setVisibility(show?View.VISIBLE:View.GONE);LinearLayout.LayoutParams p=(LinearLayout.LayoutParams)analogPreview.getLayoutParams();p.width=dp(value.size==0?46:value.size==2?84:66);p.height=p.width;analogPreview.setLayoutParams(p);}
  }
 }
 @Override public void onSaveInstanceState(Bundle state){super.onSaveInstanceState(state);if(value!=null){state.putInt("palette",value.palette);state.putInt("font",value.font);state.putBoolean("dense",value.dense);state.putInt("size",value.size);state.putInt("clock",value.clock);}}
}
