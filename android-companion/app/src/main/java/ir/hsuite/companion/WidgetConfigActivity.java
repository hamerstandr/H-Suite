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
 private final android.os.Handler previewHandler=new android.os.Handler(android.os.Looper.getMainLooper());
 private final Runnable minutePreview=new Runnable(){public void run(){refresh();previewHandler.postDelayed(this,Math.max(100,WidgetClockText.nextMinute(System.currentTimeMillis())-System.currentTimeMillis()));}};
 private int id;private WidgetStyle value;private TextView previewDate,previewClock,previewDetail,previewRefresh;private LinearLayout preview;
 private boolean light,occasionPreview,prayerPreview;private int selectedClock,selectedHourMode;private Button styleSelector;private RadioGroup hourGroup;private int hour24Id,hour12Id;private Dialog styleDialog;private final Map<Integer,LinearLayout> clockTiles=new LinkedHashMap<>();private final Map<Integer,TextView> clockSamples=new LinkedHashMap<>();private Spinner colors,fonts,sizes,numbers,prayerStyles,opacities,prayerFrames;private LinearLayout clockSettings,prayerSettings,opacitySettings,previewPrayers,previewPrayerRow;private final java.util.List<TextView> prayerSamples=new ArrayList<>();private Switch compact;private AnalogClock analogPreview;
 private int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 @Override public void onCreate(Bundle state){light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);super.onCreate(state);setResult(RESULT_CANCELED);
  id=getIntent().getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,AppWidgetManager.INVALID_APPWIDGET_ID);if(id<=0||!owned()){finish();return;}
  light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);value=new WidgetStylePrefs(this).get(id);if(state!=null)value=new WidgetStyle(state.getInt("palette",value.palette),state.getInt("font",value.font),state.getBoolean("dense",value.dense),state.getInt("size",value.size),state.getInt("clock",value.clock),state.getInt("digits",value.digits),state.getInt("hourMode",value.hourMode),state.getInt("prayerStyle",value.prayerStyle),state.getInt("opacity",value.opacity),state.getInt("prayerFrame",value.prayerFrame));
  selectedClock=value.clock==1?0:value.clock;selectedHourMode=value.hourMode;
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
    TextView nativeClock=new TextView(this);nativeClock.setIncludeFontPadding(false);nativeClock.setTextSize(36);nativeClock.setTextColor(ink);nativeClock.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);preview.addView(nativeClock,new LinearLayout.LayoutParams(-1,-2));previewClock=nativeClock;
    if(android.os.Build.VERSION.SDK_INT>=31){
      analogPreview=new AnalogClock(this);analogPreview.setDial(Icon.createWithResource(this,R.drawable.widget_clock_dial));analogPreview.setHourHand(Icon.createWithResource(this,R.drawable.widget_clock_hour));analogPreview.setMinuteHand(Icon.createWithResource(this,R.drawable.widget_clock_minute));analogPreview.setTimeZone(zone.getId());
      LinearLayout.LayoutParams clockParams=new LinearLayout.LayoutParams(dp(66),dp(66));clockParams.gravity=Gravity.CENTER;preview.addView(analogPreview,clockParams);
    }
    previewDetail=text(preview,prefs.nextPrayerDisplay(Instant.now()).map(n->n.prayer.shortLabel()+"  "+PrayerTimes.time(n.instant,prefs.city().zone)).orElse("اوقات شرعی "+prefs.city().name),14,ink,true);
  }
  if(prayer){previewPrayers=new LinearLayout(this);previewPrayers.setOrientation(LinearLayout.VERTICAL);preview.addView(previewPrayers,new LinearLayout.LayoutParams(-1,-2));for(int i=0;i<1;i++){LinearLayout row=new LinearLayout(this);row.setOrientation(LinearLayout.HORIZONTAL);previewPrayerRow=row;previewPrayers.addView(row);for(int k=0;k<6;k++){TextView cell=new TextView(this);cell.setGravity(Gravity.CENTER);cell.setPadding(dp(2),dp(4),dp(2),dp(4));row.addView(cell,new LinearLayout.LayoutParams(0,-2,1));prayerSamples.add(cell);}}}
  if(prayer)previewRefresh=text(preview,"",13,muted,false);
  for(TextView t:new TextView[]{previewDate,previewClock,previewDetail})t.setGravity(Gravity.CENTER);occasionPreview=occasion;prayerPreview=prayer;
  text(page,"پیش‌نمایش زندهٔ رنگ و فونت",12,muted,true);
  LinearLayout appearance=section(page);text(appearance,"رنگ و فونت",18,ink,true);text(appearance,"ترکیب رنگی و قلم را از روی پیش‌نمایش انتخاب کنید.",12,muted,false);
  colors=spinner(appearance,WidgetStyle.PALETTES,value.palette);fonts=spinner(appearance,WidgetStyle.FONTS,value.font);
  LinearLayout layout=section(page);text(layout,"چینش و اندازه",18,ink,true);text(layout,"اندازهٔ محتوا",13,ink,true);sizes=spinner(layout,WidgetStyle.SIZES,value.size);text(layout,"اندازهٔ واقعی ابزارک را با نگه‌داشتن آن در صفحهٔ اصلی تغییر دهید؛ محتوا خود را با فضای موجود هماهنگ می‌کند.",12,muted,false);
  clockSettings=new LinearLayout(this);clockSettings.setOrientation(LinearLayout.VERTICAL);
  prayerSettings=new LinearLayout(this);prayerSettings.setOrientation(LinearLayout.VERTICAL);
  opacitySettings=new LinearLayout(this);opacitySettings.setOrientation(LinearLayout.VERTICAL);
  if(!occasion){
   text(clockSettings,"قالب ساعت",15,ink,true);hourGroup=new RadioGroup(this);hourGroup.setOrientation(RadioGroup.HORIZONTAL);hourGroup.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
   RadioButton h24=new RadioButton(this),h12=new RadioButton(this);hour24Id=View.generateViewId();hour12Id=View.generateViewId();
   h24.setId(hour24Id);h12.setId(hour12Id);h24.setText(WidgetStyle.HOUR_MODES[0]);h12.setText(WidgetStyle.HOUR_MODES[1]);h24.setTextColor(ink);h12.setTextColor(ink);h24.setMinHeight(dp(48));h12.setMinHeight(dp(48));
   hourGroup.addView(h24,new RadioGroup.LayoutParams(0,-2,1));hourGroup.addView(h12,new RadioGroup.LayoutParams(0,-2,1));clockSettings.addView(hourGroup,new LinearLayout.LayoutParams(-1,-2));
   hourGroup.check(selectedHourMode==1?hour12Id:hour24Id);hourGroup.setOnCheckedChangeListener((g,v)->{selectedHourMode=v==hour12Id?1:0;refresh();});
   text(clockSettings,"سبک ارقام ساعت",15,ink,true);numbers=spinner(clockSettings,WidgetStyle.NUMERALS,value.digits);if(!PrayerAlarm.exactAllowed(this))text(clockSettings,"برای نمایش مستقل رقم‌ها روی صفحهٔ اصلی، مجوز زمان‌بندی دقیق لازم است؛ بدون آن ساعت زنده از زبان دستگاه استفاده می‌کند.",12,muted,false);
   text(prayerSettings,"سبک نمایش اوقات شرعی",18,ink,true);prayerStyles=spinner(prayerSettings,prayer?WidgetStyle.PRAYER_STYLES:Arrays.copyOf(WidgetStyle.PRAYER_STYLES,2),prayer?value.prayerStyle:Math.min(value.prayerStyle,1));prayerStyles.setContentDescription("ترتیب نمایش اوقات شرعی");
   if(prayer){text(prayerSettings,"استایل جدول اوقات شرعی",16,ink,true);prayerFrames=spinner(prayerSettings,WidgetStyle.PRAYER_FRAMES,value.prayerFrame);prayerFrames.setContentDescription("استایل جدول اوقات شرعی");}
  }
  text(opacitySettings,"شفافیت ابزارک",18,ink,true);opacities=spinner(opacitySettings,WidgetStyle.OPACITIES,value.opacity);opacities.setContentDescription("شفافیت ابزارک");
  text(opacitySettings,"پس‌زمینه شفاف‌تر می‌شود؛ متن و ساعت خوانا باقی می‌مانند.",12,muted,false);
  text(layout,occasion?"ظاهر ابزارک":"سبک ساعت",16,ink,true);styleSelector=action(layout,occasion?"تنظیم ظاهر ابزارک":WidgetStyle.CLOCKS[selectedClock]+"  ‹",false);
  styleSelector.setSingleLine(false);styleSelector.setMaxLines(3);styleSelector.setOnClickListener(v->showStylePicker());
  compact=new Switch(this);compact.setText("چینش فشرده");compact.setTextColor(ink);compact.setChecked(value.dense);compact.setMinHeight(dp(48));layout.addView(compact);text(layout,"تنظیم فشرده، جزئیات غیرضروری را کم می‌کند.",12,muted,false);
  AdapterView.OnItemSelectedListener changed=new AdapterView.OnItemSelectedListener(){@Override public void onItemSelected(AdapterView<?> p,View v,int position,long row){refresh();}@Override public void onNothingSelected(AdapterView<?> p){}};colors.setOnItemSelectedListener(changed);fonts.setOnItemSelectedListener(changed);sizes.setOnItemSelectedListener(changed);if(numbers!=null)numbers.setOnItemSelectedListener(changed);if(prayerStyles!=null)prayerStyles.setOnItemSelectedListener(changed);if(prayerFrames!=null)prayerFrames.setOnItemSelectedListener(changed);opacities.setOnItemSelectedListener(changed);compact.setOnCheckedChangeListener((b,c)->refresh());
  Button save=action(page,"ذخیرهٔ ظاهر",true);save.setOnClickListener(v->{if(!owned()){finish();return;}refresh();new WidgetStylePrefs(this).save(id,value);CalendarWidget.update(this,AppWidgetManager.getInstance(this),id);CalendarWidget.scheduleClockRefresh(this);setResult(RESULT_OK,new Intent().putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,id));finish();});
  Button reset=action(page,"بازگشت به پیش‌فرض",false);reset.setOnClickListener(v->{colors.setSelection(0);fonts.setSelection(1);sizes.setSelection(1);selectedClock=0;selectedHourMode=0;if(hourGroup!=null)hourGroup.check(hour24Id);if(numbers!=null)numbers.setSelection(0);if(prayerStyles!=null)prayerStyles.setSelection(0);if(prayerFrames!=null)prayerFrames.setSelection(0);opacities.setSelection(0);compact.setChecked(false);refresh();});
  Button close=action(page,"لغو",false);close.setOnClickListener(v->finish());
  if(android.os.Build.VERSION.SDK_INT>=30)scroll.setOnApplyWindowInsetsListener((view,insets)->{android.graphics.Insets bars=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());view.setPadding(bars.left,bars.top,bars.right,bars.bottom);return insets;});else scroll.setFitsSystemWindows(true);setContentView(scroll);scroll.requestApplyInsets();refresh();if(state!=null&&state.getBoolean("appearanceOpen"))scroll.post(this::showStylePicker);
 }
 private boolean owned(){AppWidgetProviderInfo info=AppWidgetManager.getInstance(this).getAppWidgetInfo(id);if(info==null||!getPackageName().equals(info.provider.getPackageName()))return false;for(Class<?> provider:CalendarWidget.PROVIDERS)if(provider.getName().equals(info.provider.getClassName()))return true;return false;}
 private TextView text(LinearLayout parent,String value,int sp,int color,boolean bold){TextView t=new TextView(this);t.setText(value);t.setTextSize(sp);t.setTextColor(color);if(bold)t.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);parent.addView(t,new LinearLayout.LayoutParams(-1,-2));return t;}
 private GradientDrawable glass(int top,int bottom,int border,int radius){GradientDrawable drawable=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{top,bottom});drawable.setCornerRadius(dp(radius));drawable.setStroke(dp(1),border);return drawable;}
 private LinearLayout section(LinearLayout page){LinearLayout v=new LinearLayout(this);v.setOrientation(LinearLayout.VERTICAL);v.setPadding(dp(12),dp(10),dp(12),dp(10));v.setBackground(glass(light?0xfff8fcfd:0xff233e50,light?0xffe3edf1:0xff162b3f,light?0xffb3cdd4:0xff486d7c,16));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(8),0,dp(8));page.addView(v,p);return v;}
 private Button action(LinearLayout page,String title,boolean primary){Button b=new Button(this);b.setText(title);b.setAllCaps(false);b.setTextSize(14);b.setTextColor(primary?(light?0xffffffff:0xff10323c):(light?0xff17334c:0xfff3f9ff));b.setMinHeight(dp(48));b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x336fdbc8),primary?glass(light?0xff087366:0xff87e2cb,light?0xff08645c:0xff72e0ce,light?0xff087366:0xff87e2cb,12):glass(light?0xfff9fcfd:0xff284452,light?0xffe3eef2:0xff1b3446,light?0xffb3cdd4:0xff486d7c,12),null));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(4),0,dp(4));page.addView(b,p);return b;}
 private Spinner spinner(LinearLayout page,String[] options,int selected){Spinner t=new Spinner(this);ArrayAdapter<String> a=new ArrayAdapter<>(this,android.R.layout.simple_spinner_item,options);a.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);t.setAdapter(a);t.setSelection(selected);t.setMinimumHeight(dp(48));t.setContentDescription(options==WidgetStyle.PALETTES?"رنگ‌بندی ابزارک":options==WidgetStyle.FONTS?"فونت ابزارک":options==WidgetStyle.SIZES?"اندازهٔ محتوا":options==WidgetStyle.NUMERALS?"شکل ارقام ساعت":"سبک ساعت");page.addView(t,new LinearLayout.LayoutParams(-1,dp(52)));return t;}
 private void showStylePicker(){
   if(styleDialog!=null&&styleDialog.isShowing())return;
   refresh();clockTiles.clear();clockSamples.clear();
   Dialog dialog=new Dialog(this,light?android.R.style.Theme_DeviceDefault_Light_NoActionBar:android.R.style.Theme_DeviceDefault_NoActionBar);styleDialog=dialog;
   LinearLayout frame=new LinearLayout(this);frame.setOrientation(LinearLayout.VERTICAL);frame.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
   frame.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{light?0xffedf6f4:0xff101e32,light?0xffd9e8ef:0xff183b46}));
   int ink=light?0xff17334c:0xfff3f9ff,muted=light?0xff4a6573:0xffc7dbe2;
   LinearLayout header=new LinearLayout(this);header.setOrientation(LinearLayout.HORIZONTAL);header.setGravity(Gravity.CENTER_VERTICAL);header.setPadding(dp(12),dp(4),dp(12),dp(4));frame.addView(header,new LinearLayout.LayoutParams(-1,-2));
   Button back=new Button(this);back.setText("‹ بازگشت");back.setAllCaps(false);back.setMinHeight(dp(48));back.setTextColor(ink);back.setOnClickListener(v->dialog.dismiss());header.addView(back,new LinearLayout.LayoutParams(-2,-2));
   TextView heading=new TextView(this);heading.setText("ظاهر ابزارک");heading.setTextSize(21);heading.setTextColor(ink);heading.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);heading.setGravity(Gravity.CENTER);header.addView(heading,new LinearLayout.LayoutParams(0,-2,1));
   ScrollView scroll=new ScrollView(this);LinearLayout content=new LinearLayout(this);content.setOrientation(LinearLayout.VERTICAL);content.setPadding(dp(16),dp(4),dp(16),dp(16));scroll.addView(content,new ScrollView.LayoutParams(-1,-2));frame.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
   TextView label=text(content,"پیش‌نمایش زنده",15,muted,true);label.setGravity(Gravity.CENTER);
   LinearLayout home=(LinearLayout)preview.getParent();int previewIndex=home.indexOfChild(preview);ViewGroup.LayoutParams original=preview.getLayoutParams();home.removeView(preview);content.addView(preview,original);
   if(!occasionPreview){LinearLayout clock=section(content);text(clock,"سبک‌های ساعت",18,ink,true);text(clock,"برای انتخاب، روی سبک دلخواه بزنید.",13,muted,false);buildClockGrid(clock,ink,muted);clock.addView(clockSettings,new LinearLayout.LayoutParams(-1,-2));
     LinearLayout prayer=section(content);prayer.addView(prayerSettings,new LinearLayout.LayoutParams(-1,-2));}
   LinearLayout opacity=section(content);opacity.addView(opacitySettings,new LinearLayout.LayoutParams(-1,-2));
   Button done=action(frame,"اعمال و بازگشت",true);done.setOnClickListener(v->dialog.dismiss());
   dialog.setOnDismissListener(d->{clockTiles.clear();clockSamples.clear();styleDialog=null;content.removeView(preview);home.addView(preview,previewIndex,original);detach(clockSettings);detach(prayerSettings);detach(opacitySettings);refresh();});
   dialog.setContentView(frame);dialog.show();Window w=dialog.getWindow();if(w!=null){w.setLayout(-1,-1);w.setStatusBarColor(light?0xffedf6f4:0xff101e32);w.setNavigationBarColor(light?0xffd9e8ef:0xff183b46);}
   if(android.os.Build.VERSION.SDK_INT>=30)frame.setOnApplyWindowInsetsListener((v,insets)->{android.graphics.Insets bars=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());v.setPadding(bars.left,bars.top,bars.right,bars.bottom);return insets;});
   frame.requestApplyInsets();refresh();
 }
 private static void detach(View v){if(v.getParent() instanceof ViewGroup p)p.removeView(v);}
 private void buildClockGrid(LinearLayout parent,int ink,int muted){
  int[] ids=WidgetStyle.pickerClockIds(android.os.Build.VERSION.SDK_INT);
  boolean found=false;for(int face:ids)found|=face==selectedClock;if(!found)selectedClock=0;
  LinearLayout row=null;
  for(int i=0;i<ids.length;i++){
   final int face=ids[i];
   if(i%2==0){row=new LinearLayout(this);row.setOrientation(LinearLayout.HORIZONTAL);parent.addView(row,new LinearLayout.LayoutParams(-1,-2));}
   LinearLayout tile=new LinearLayout(this);tile.setOrientation(LinearLayout.VERTICAL);tile.setGravity(Gravity.CENTER);tile.setPadding(dp(5),dp(8),dp(5),dp(6));tile.setMinimumHeight(dp(112));tile.setClickable(true);tile.setFocusable(true);
   LinearLayout.LayoutParams box=new LinearLayout.LayoutParams(0,-2,1f);box.setMargins(dp(4),dp(4),dp(4),dp(4));row.addView(tile,box);
   TextView sample=new TextView(this);sample.setGravity(Gravity.CENTER);sample.setTextDirection(View.TEXT_DIRECTION_LTR);sample.setIncludeFontPadding(false);sample.setMaxLines(face==10?1:2);sample.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
   String display=face==1?"1:54 PM":face==2?"◷":(face==3||face==7||face==8)?"13\n54":"13:54";
   sample.setText(display);sample.setTextSize(face==10?15:face==2?22:WidgetStyle.prefersStacked(face)?23:28);sample.setAutoSizeTextTypeUniformWithConfiguration(12,face==10?18:30,1,android.util.TypedValue.COMPLEX_UNIT_SP);sample.setLineSpacing(0,.88f);sample.setTextColor(ink);tile.addView(sample,new LinearLayout.LayoutParams(-1,dp(70)));
   TextView label=text(tile,WidgetStyle.CLOCKS[face],13,muted,true);label.setGravity(Gravity.CENTER);label.setMaxLines(2);label.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
   tile.setOnClickListener(v->{selectedClock=face;refresh();});
   clockTiles.put(face,tile);clockSamples.put(face,sample);
   if(i==ids.length-1&&i%2==0){View spacer=new View(this);row.addView(spacer,new LinearLayout.LayoutParams(0,1,1f));}
  }
 }
 private void refreshClockGrid(WidgetStyle.Colors c,Typeface type){
   for(Map.Entry<Integer,LinearLayout> entry:clockTiles.entrySet()){
     int face=entry.getKey();LinearLayout tile=entry.getValue();TextView sample=clockSamples.get(face);boolean active=face==selectedClock;
     tile.setSelected(active);tile.setContentDescription(WidgetStyle.CLOCKS[face]+(active?"، انتخاب شده":"، انتخاب سبک ساعت"));
     tile.setBackground(new RippleDrawable(ColorStateList.valueOf(0x336fdbc8),glass(c.top,c.bottom,active?c.accent:c.stroke,14),null));
     int script=value.numeralScript(java.util.Locale.getDefault().getLanguage());sample.setTextColor(c.ink);sample.setTypeface(face==2?type:WidgetClockFace.typeface(this,face,script));sample.setTextScaleX(WidgetClockFace.scale(face));
     sample.setText(WidgetClockFace.tint(WidgetClockFace.sample(face,script,value.hourMode),face,c));
     sample.setBackgroundResource(WidgetClockFace.decoration(face,face==10,c));
     LinearLayout.LayoutParams p=(LinearLayout.LayoutParams)sample.getLayoutParams();p.width=face==10?dp(70):-1;p.height=dp(70);sample.setLayoutParams(p);
   }
 }
 private void refresh(){if(compact==null||colors==null||fonts==null||sizes==null||preview==null)return;value=new WidgetStyle(colors.getSelectedItemPosition(),fonts.getSelectedItemPosition(),compact.isChecked(),sizes.getSelectedItemPosition(),occasionPreview?0:selectedClock,numbers==null?value.digits:numbers.getSelectedItemPosition(),selectedHourMode,prayerStyles==null?value.prayerStyle:prayerStyles.getSelectedItemPosition(),opacities==null?value.opacity:opacities.getSelectedItemPosition(),prayerFrames==null?value.prayerFrame:prayerFrames.getSelectedItemPosition());WidgetStyle.Colors c=value.colors(light);preview.setBackgroundResource(CalendarWidget.background(value,light));Typeface type=switch(value.font){case 1->getResources().getFont(R.font.vazirmatn);case 2->getResources().getFont(R.font.estedad);case 3->getResources().getFont(R.font.notonaskharabic);default->Typeface.DEFAULT;};for(TextView t:new TextView[]{previewDate,previewClock,previewDetail}){t.setTypeface(type,Typeface.BOLD);t.setTextColor(c.ink);}previewClock.setTextSize(value.fontSize(occasionPreview?(value.dense?17:22):(value.dense?26:36)));previewDate.setTextSize(value.dateSize(prayerPreview,value.dense,occasionPreview));previewDetail.setTextSize(value.detailSize(prayerPreview,value.dense,occasionPreview));previewDetail.setTextColor(c.accent);previewDetail.setVisibility(!occasionPreview&&prayerPreview&&!value.showNextPrayerSummary(true)||value.dense&&!prayerPreview?View.GONE:View.VISIBLE);if(previewRefresh!=null){previewRefresh.setGravity(Gravity.CENTER);Instant previewNow=Instant.now();CalendarPrefs previewPrefs=new CalendarPrefs(this);previewRefresh.setText(WidgetMinuteLabel.remaining(previewNow,previewPrefs.nextPrayerDisplay(previewNow).map(n->n.instant).orElse(null)));previewRefresh.setTextColor(c.muted);}
  if(!occasionPreview){CalendarPrefs p=new CalendarPrefs(this);previewDetail.setText(p.nextPrayerDisplay(Instant.now()).map(n->value.prayerText(n.prayer.shortLabel(),PrayerTimes.time(n.instant,p.city().zone),"  ")).orElse(p.city().name));if(previewPrayers!=null){previewPrayers.setVisibility(value.showPrayerGrid()?View.VISIBLE:View.GONE);previewPrayerRow.setBackgroundResource(WidgetPrayerFrame.group(value,light));int framePad=value.groupPrayerFrame()?dp(2):0;previewPrayerRow.setPadding(framePad,framePad,framePad,framePad);java.util.Optional<PrayerTimes.Next> next=p.nextPrayerDisplay(Instant.now());java.util.Map<PrayerTimes.Prayer,Instant> times=p.prayerTimes(LocalDate.now(p.city().zone));for(int i=0;i<prayerSamples.size();i++){PrayerTimes.Prayer k=PrayerTimes.DISPLAY[i];TextView cell=prayerSamples.get(i);cell.setText(value.prayerText(k.shortLabel(),PrayerTimes.time(times.get(k),p.city().zone),"\n"));boolean upcoming=next.map(n->n.prayer==k).orElse(false);cell.setBackgroundResource(WidgetPrayerFrame.cell(value,light,upcoming));cell.setTextColor(upcoming?c.accent:c.ink);cell.setTypeface(type);cell.setTextSize(12);}}}
  if(styleSelector!=null&&!occasionPreview){styleSelector.setText(WidgetStyle.CLOCKS[selectedClock]+"  ‹\n"+WidgetStyle.NUMERALS[value.digits]+" · "+WidgetStyle.HOUR_MODES[value.hourMode]);styleSelector.setContentDescription("انتخاب سبک ساعت، "+WidgetStyle.CLOCKS[selectedClock]);}
  refreshClockGrid(c,type);
  if(!occasionPreview){TextView nativeClock=previewClock;
    android.os.Bundle options=AppWidgetManager.getInstance(this).getAppWidgetOptions(id);
    int height=options.getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_HEIGHT,prayerPreview?356:252);
    int width=options.getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_WIDTH,prayerPreview?320:180);
    width=Math.min(width,Math.max(120,(int)(getResources().getDisplayMetrics().widthPixels/getResources().getDisplayMetrics().density)-70));
    WidgetStyle fitted=value.fit(prayerPreview,height,width);boolean small=prayerPreview&&fitted.compactPrayer(height);
    int script=fitted.numeralScript(java.util.Locale.getDefault().getLanguage());boolean isAnalog=fitted.analog(android.os.Build.VERSION.SDK_INT);java.time.ZoneId zone=prayerPreview?new CalendarPrefs(this).city().zone:LocalCalendar.IRAN;String format=WidgetClockText.format(LocalTime.now(zone),script,fitted.hourMode,!isAnalog&&fitted.stackedClock(prayerPreview,small,height,width));CharSequence styled=WidgetClockRenderer.label(format,fitted.clock,c,fitted.hourMode==1);
    nativeClock.setMaxLines(fitted.stackedClock(prayerPreview,small,height,width)?2:1);
    nativeClock.setTextDirection(View.TEXT_DIRECTION_LTR);nativeClock.setTypeface(WidgetClockFace.typefaceForGroup(this,fitted.displayClockGroup(prayerPreview,small,height,width),fitted.numeralScript(java.util.Locale.getDefault().getLanguage())));nativeClock.setTextScaleX(WidgetClockFace.scale(fitted.clock));
    nativeClock.setText(styled);nativeClock.setTextSize(fitted.clockSize(prayerPreview,small,height,width));nativeClock.setTextColor(fitted.vividClock()?c.accent:c.ink);
    boolean ring=fitted.ringClock(prayerPreview,small,height,width);nativeClock.setBackgroundResource(WidgetClockFace.decoration(fitted.clock,ring,c));
    LinearLayout.LayoutParams clockBox=(LinearLayout.LayoutParams)nativeClock.getLayoutParams();clockBox.width=ring?dp(120):-1;clockBox.height=ring?dp(120):-2;clockBox.gravity=Gravity.CENTER;nativeClock.setLayoutParams(clockBox);
    boolean show=fitted.analog(android.os.Build.VERSION.SDK_INT)&&analogPreview!=null;nativeClock.setVisibility(View.VISIBLE);if(show){nativeClock.setTextSize(fitted.analogTimeSize(prayerPreview,small,width));nativeClock.setTextColor(c.ink);nativeClock.setBackgroundResource(0);}
    if(analogPreview!=null){analogPreview.setVisibility(show?View.VISIBLE:View.GONE);LinearLayout.LayoutParams p=(LinearLayout.LayoutParams)analogPreview.getLayoutParams();p.width=dp(value.size==0?46:value.size==2?84:66);p.height=p.width;analogPreview.setLayoutParams(p);}
  }
 }
 @Override protected void onStart(){super.onStart();if(preview!=null){previewHandler.removeCallbacks(minutePreview);previewHandler.postDelayed(minutePreview,Math.max(100,WidgetClockText.nextMinute(System.currentTimeMillis())-System.currentTimeMillis()));}}
 @Override protected void onStop(){previewHandler.removeCallbacks(minutePreview);super.onStop();}
 @Override public void onSaveInstanceState(Bundle state){super.onSaveInstanceState(state);if(value!=null){state.putInt("palette",value.palette);state.putInt("font",value.font);state.putBoolean("dense",value.dense);state.putInt("size",value.size);state.putInt("clock",value.clock);state.putInt("digits",value.digits);state.putInt("hourMode",value.hourMode);state.putInt("prayerStyle",value.prayerStyle);state.putInt("opacity",value.opacity);state.putInt("prayerFrame",value.prayerFrame);state.putBoolean("appearanceOpen",styleDialog!=null&&styleDialog.isShowing());}}
}
