package ir.hsuite.companion;
import android.Manifest;
import android.app.*;
import android.appwidget.AppWidgetManager;
import android.content.*;
import android.content.pm.PackageManager;
import android.content.res.ColorStateList;
import android.graphics.*;
import android.graphics.drawable.*;
import android.net.Uri;
import android.media.AudioManager;
import android.os.*;
import android.provider.Settings;
import android.text.InputFilter;
import android.view.*;
import android.widget.*;
import java.time.*;
import java.util.*;

public final class CalendarActivity extends Activity {
 private CalendarPrefs data;private OccasionTable occasions;private LocalDate selected;
 private int prayerPage=-1,conversionMode=0;private boolean calendarConverter;private LocalDate converted;private String[] conversionInput=new String[]{"","",""};private boolean prayers,light,prayerSettings,calendarAgenda,calendarTools,calendarSettings,returnToCalendarSettings;private int bg,surface,raised,ink,muted,accent,onAccent,stroke;
 private LinearLayout content;private Runnable conversionRefresh;
 private PrayerLocationChooser location;
 private final int NOTIFY_CODE=83,AUDIO_PICK=84;
 private int dp(float n){return Math.round(n*getResources().getDisplayMetrics().density);}
 @Override public void onCreate(Bundle state){
   light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);super.onCreate(state);
   if(Build.VERSION.SDK_INT>=33){setRecentsScreenshotEnabled(false);getOnBackInvokedDispatcher().registerOnBackInvokedCallback(android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT,this::navigateBack);}
   getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
   data=new CalendarPrefs(this);occasions=new OccasionTable(this);selected=LocalCalendar.today();
   prayers=getIntent().getBooleanExtra("prayers",false);
   if(state!=null){try{selected=LocalDate.parse(state.getString("date",selected.toString()));}catch(Exception ignored){}prayers=state.getBoolean("prayers");prayerSettings=state.getBoolean("prayerSettings");prayerPage=Math.max(-1,Math.min(3,state.getInt("prayerPage",-1)));calendarAgenda=state.getBoolean("calendarAgenda");calendarTools=state.getBoolean("calendarTools");calendarSettings=state.getBoolean("calendarSettings");returnToCalendarSettings=state.getBoolean("returnToCalendarSettings");calendarConverter=state.getBoolean("calendarConverter");conversionMode=Math.max(0,Math.min(2,state.getInt("conversionMode")));String[] restored=state.getStringArray("conversionInput");if(restored!=null&&restored.length==3)conversionInput=restored;try{converted=LocalDate.parse(state.getString("converted",""));}catch(DateTimeException ignored){}if(calendarTools){calendarSettings=false;prayers=false;prayerSettings=false;calendarConverter=false;returnToCalendarSettings=true;}}
   light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);palette();location=new PrayerLocationChooser(this,data,light,()->{PrayerAlarm.schedule(this);CalendarWidget.updateAll(this);render();syncOfficial();});render();
 }
 @Override protected void onSaveInstanceState(Bundle state){super.onSaveInstanceState(state);state.putString("date",selected.toString());state.putBoolean("prayers",prayers);state.putBoolean("prayerSettings",prayerSettings);state.putInt("prayerPage",prayerPage);state.putBoolean("calendarAgenda",calendarAgenda);state.putBoolean("calendarTools",calendarTools);state.putBoolean("calendarSettings",calendarSettings);state.putBoolean("returnToCalendarSettings",returnToCalendarSettings);state.putBoolean("calendarConverter",calendarConverter);state.putInt("conversionMode",conversionMode);state.putStringArray("conversionInput",conversionInput);if(converted!=null)state.putString("converted",converted.toString());}
 @Override protected void onResume(){super.onResume();boolean selectedLight=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);if(selectedLight!=light)applyAppearance(selectedLight);PrayerAlarm.schedule(this);CalendarWidget.updateAll(this);if(prayers||calendarTools||calendarSettings)render();syncOfficial();getWindow().clearFlags(WindowManager.LayoutParams.FLAG_SECURE);}
 @Override protected void onPause(){if(location!=null)location.cancel();getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);super.onPause();}
 private void palette(){bg=light?0xffeef4f7:0xff0c162b;surface=light?0xfff9fcff:0xff172b40;raised=light?0xffe2eef1:0xff21394b;ink=light?0xff14263a:0xfff5fcff;muted=light?0xff465d70:0xffbdd3e0;accent=light?0xff086d68:0xff72e0ce;onAccent=light?Color.WHITE:0xff10323c;stroke=light?0xffb4ced6:0xff4b6a7c;}
 private GradientDrawable glass(int top,int bottom,int border,int radius){GradientDrawable d=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{top,bottom});d.setCornerRadius(dp(radius));d.setStroke(dp(1),border);return d;}
 private LinearLayout vertical(){LinearLayout v=new LinearLayout(this);v.setOrientation(LinearLayout.VERTICAL);return v;}
 private LinearLayout row(){LinearLayout v=new LinearLayout(this);v.setOrientation(LinearLayout.HORIZONTAL);v.setGravity(Gravity.CENTER_VERTICAL);return v;}
 private TextView label(String s,int size,int color,boolean bold){TextView v=new TextView(this);v.setText(s);v.setTextSize(size);v.setTextColor(color);v.setLineSpacing(dp(1),1.07f);if(bold)v.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);return v;}
 private TextView text(LinearLayout host,String s,int size,int color,boolean bold){TextView v=label(s,size,color,bold);host.addView(v,new LinearLayout.LayoutParams(-1,-2));return v;}
 private LinearLayout card(){LinearLayout v=vertical();v.setBackground(glass(raised,surface,stroke,20));v.setPadding(dp(13),dp(12),dp(13),dp(12));LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,0,0,dp(10));content.addView(v,p);return v;}
 private Button button(String text,boolean active,Runnable action){Button b=new Button(this);b.setText(text);b.setTextColor(active?onAccent:ink);b.setTextSize(13);b.setAllCaps(false);b.setMinHeight(dp(48));b.setMinimumHeight(dp(48));b.setMinWidth(0);b.setMinimumWidth(0);b.setPadding(dp(8),dp(4),dp(8),dp(4));b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x3383e5d3),glass(active?accent:raised,active?accent:surface,active?accent:stroke,12),null));b.setOnClickListener(v->action.run());return b;}
 private void addButton(LinearLayout row,String text,boolean active,Runnable action){Button b=button(text,active,action);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-2,1);p.setMargins(dp(2),dp(3),dp(2),dp(3));row.addView(b,p);}
 private void fullButton(LinearLayout parent,String text,boolean active,Runnable action){Button b=button(text,active,action);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.setMargins(0,dp(4),0,dp(4));parent.addView(b,p);}
 private AlertDialog.Builder dialog(){return new AlertDialog.Builder(this,light?R.style.HSuiteDialogLight:R.style.HSuiteDialogDark);}
 private GradientDrawable circle(int fill,int border){GradientDrawable d=new GradientDrawable();d.setShape(GradientDrawable.OVAL);d.setColor(fill);d.setStroke(dp(1),border);return d;}
 private void icon(Button b,int drawable,int color){Drawable d=getDrawable(drawable);if(d!=null){d=d.mutate();d.setTint(color);d.setBounds(0,0,dp(18),dp(18));b.setCompoundDrawablesRelative(d,null,null,null);b.setCompoundDrawablePadding(dp(6));}}
 private void headerDate(){
   LocalCalendar.Date d=LocalCalendar.fromGregorian(selected);
   LinearLayout hero=card();hero.setBackground(glass(0xff135c80,0xff075d58,0xff68b8c5,22));
   boolean compact=CalendarPresentation.compactHeader(getResources().getConfiguration().screenWidthDp,getResources().getConfiguration().fontScale);
   LinearLayout line=row();hero.addView(line);
   TextView number=label(LocalCalendar.fa(d.day),30,0xfff3ffff,true);number.setGravity(Gravity.CENTER);number.setBackground(circle(0xff277d89,0xff9bded9));number.setContentDescription("روز "+LocalCalendar.fa(d.day));
   int badge=compact?Math.max(68,Math.min(88,Math.round(68*getResources().getConfiguration().fontScale))):68;
   line.addView(number,new LinearLayout.LayoutParams(dp(badge),dp(badge)));
   LinearLayout labels=vertical();LinearLayout.LayoutParams nameParams=new LinearLayout.LayoutParams(0,-2,1);nameParams.setMarginStart(dp(12));line.addView(labels,nameParams);
   text(labels,CalendarPresentation.weekday(selected),13,0xffd1f6ec,true);
   text(labels,LocalCalendar.MONTHS[d.month-1]+" "+LocalCalendar.fa(d.year),22,Color.WHITE,true);
   text(labels,selected.equals(LocalCalendar.today())?"امروز":"تاریخ انتخاب‌شده",12,0xffd1f6ec,false);
   CalendarDial dial=new CalendarDial(this,0xff124b61,0xfff3ffff,0xff94e5d8);
   if(!compact)line.addView(dial,new LinearLayout.LayoutParams(dp(60),dp(60)));
   LinearLayout second=row();hero.addView(second);LinearLayout dates=vertical();LinearLayout.LayoutParams dateParams=new LinearLayout.LayoutParams(0,-2,1);dateParams.topMargin=dp(6);second.addView(dates,dateParams);
   text(dates,"میلادی  "+CalendarPresentation.gregorian(selected),12,Color.WHITE,false);
   text(dates,"قمری تخمینی  "+CalendarPresentation.hijri(selected),12,Color.WHITE,false);
   LinearLayout clockGroup=vertical();
   if(compact){LinearLayout clockRow=row();hero.addView(clockRow);clockRow.addView(dial,new LinearLayout.LayoutParams(dp(52),dp(52)));clockRow.addView(clockGroup,new LinearLayout.LayoutParams(0,-2,1));}
   else second.addView(clockGroup,new LinearLayout.LayoutParams(dp(82),-2));
   TextClock clock=new TextClock(this);clock.setFormat12Hour("HH:mm");clock.setFormat24Hour("HH:mm");clock.setTimeZone("Asia/Tehran");clock.setTextColor(Color.WHITE);clock.setTextSize(24);clock.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);clock.setGravity(Gravity.CENTER);clockGroup.addView(clock,new LinearLayout.LayoutParams(-1,-2));
   TextView zone=text(clockGroup,"ساعت تهران",10,0xffd1f6ec,false);zone.setGravity(Gravity.CENTER);
   text(hero,"قمری محاسباتی است؛ رؤیت هلال ممکن است متفاوت باشد.",10,0xffd1f6ec,false);
 }
 private void render(){
   FrameLayout root=new FrameLayout(this);root.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{bg,light?0xffdae8ef:0xff263c53,bg}));
   ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);root.addView(scroll,new FrameLayout.LayoutParams(-1,-1));
   content=vertical();content.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);content.setPadding(dp(12),dp(12),dp(12),dp(20));scroll.addView(content,new ScrollView.LayoutParams(-1,-2));
   boolean setting=calendarSettings||calendarTools||(prayers&&prayerSettings);
   LinearLayout hero=card();LinearLayout bar=row();hero.addView(bar);ImageView logo=new ImageView(this);logo.setImageResource(R.drawable.ic_calendar_date);logo.setColorFilter(accent);bar.addView(logo,new LinearLayout.LayoutParams(dp(28),dp(28)));
   LinearLayout heading=vertical();LinearLayout.LayoutParams hp=new LinearLayout.LayoutParams(0,-2,1);hp.setMarginStart(dp(9));bar.addView(heading,hp);
   String title=calendarTools?"ابزارک‌ها و همگام‌سازی":calendarConverter?"ابزارهای تقویم":calendarSettings?"تنظیمات تقویم":prayers&&prayerSettings?(prayerPage<0?"تنظیمات اذان‌گو":prayerSettingTitle(prayerPage)):"تقویم و اوقات شرعی";
   text(heading,title,18,ink,true);text(heading,setting?"تنظیمات شخصی گوشی":prayers?"اوقات شرعی • زمان محلی مکان انتخابی":"آفلاین • ساعت تهران",11,accent,true);
   Button back=button("بازگشت",false,this::navigateBack);icon(back,R.drawable.ic_calendar_back,ink);bar.addView(back,new LinearLayout.LayoutParams(-2,dp(48)));
   if(calendarTools)buildWidgetTools();else if(calendarConverter)buildDateTools();else if(calendarSettings)buildCalendarSettings();
   else if(prayers&&prayerSettings)buildPrayerSettings();
   else {
     LinearLayout tabs=row();hero.addView(tabs);
     addButton(tabs,"تقویم",!prayers,()->{prayers=false;prayerSettings=false;returnToCalendarSettings=false;render();});
     addButton(tabs,"اذان‌گو",prayers,()->{prayers=true;prayerSettings=false;returnToCalendarSettings=false;render();});
     addButton(tabs,"تنظیمات",false,()->{calendarSettings=true;render();});
     if(prayers)buildPrayers();
     else {headerDate();LinearLayout subtabs=card();LinearLayout row=row();subtabs.addView(row);
       addButton(row,"ماه",!calendarAgenda&&!calendarTools,()->{calendarAgenda=false;calendarTools=false;returnToCalendarSettings=false;render();});
       addButton(row,"برنامهٔ روز",calendarAgenda&&!calendarTools,()->{calendarAgenda=true;calendarTools=false;returnToCalendarSettings=false;render();});
       addButton(row,"ابزارهای تقویم",false,this::openDateTools);
       if(calendarAgenda)buildDayAgenda();else buildCalendar();
     }
   }
   if(Build.VERSION.SDK_INT>=30)root.setOnApplyWindowInsetsListener((v,i)->{android.graphics.Insets a=i.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());android.graphics.Insets ime=i.getInsets(WindowInsets.Type.ime());root.setPadding(a.left,a.top,a.right,Math.max(a.bottom,ime.bottom));return i;});else root.setFitsSystemWindows(true);
   setContentView(root);root.requestApplyInsets();root.post(()->{if(!root.isAttachedToWindow())return;if(Build.VERSION.SDK_INT>=30){WindowInsetsController c=root.getWindowInsetsController();if(c!=null){int flags=WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS|WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;c.setSystemBarsAppearance(light?flags:0,flags);}}else getWindow().getDecorView().setSystemUiVisibility(light?View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR:0);});
 }
 // API 33+ is handled by the registered native OnBackInvokedCallback; API 26–32 still require this override.
 @android.annotation.SuppressLint("GestureBackNavigation")
 @Override public void onBackPressed(){navigateBack();}
 private void navigateBack(){
   if(calendarSettings){calendarSettings=false;returnToCalendarSettings=false;render();return;}
   if(prayers&&prayerSettings){
     if(prayerPage>=0){prayerPage=-1;render();return;}
     prayerSettings=false;if(returnToCalendarSettings){calendarSettings=true;prayers=false;returnToCalendarSettings=false;}render();return;
   }
   if(calendarTools){calendarTools=false;calendarSettings=true;returnToCalendarSettings=false;render();return;}if(calendarConverter){calendarConverter=false;render();return;}
   finish();
 }
 private void openPrayerSettings(boolean fromCalendar){calendarSettings=false;prayers=true;prayerSettings=true;prayerPage=-1;returnToCalendarSettings=fromCalendar;render();}
 private void settingLink(String title,String detail,Runnable action){
   LinearLayout card=card();LinearLayout link=row();card.addView(link);
   LinearLayout labels=vertical();link.addView(labels,new LinearLayout.LayoutParams(0,-2,1));text(labels,title,17,ink,true);text(labels,detail,12,muted,false);
   ImageView arrow=new ImageView(this);arrow.setImageResource(R.drawable.ic_calendar_forward);arrow.setColorFilter(accent);arrow.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);link.addView(arrow,new LinearLayout.LayoutParams(dp(23),dp(23)));
   card.setMinimumHeight(dp(69));card.setClickable(true);card.setFocusable(true);card.setContentDescription(title+"؛ "+detail);card.setBackground(new RippleDrawable(ColorStateList.valueOf(0x3383e5d3),glass(raised,surface,stroke,18),null));card.setOnClickListener(v->action.run());
 }
 private void applyAppearance(boolean selectedLight){if(light==selectedLight)return;if(location!=null)location.cancel();light=selectedLight;getSharedPreferences("MainActivity",MODE_PRIVATE).edit().putBoolean("light",light).apply();setTheme(light?R.style.HSuiteAppLight:R.style.HSuiteAppDark);palette();location=new PrayerLocationChooser(this,data,light,()->{PrayerAlarm.schedule(this);CalendarWidget.updateAll(this);render();syncOfficial();});CalendarWidget.updateAll(this);render();}
 private void buildCalendarSettings(){
   LinearLayout info=card();text(info,"تنظیمات تقویم",19,ink,true);text(info,"بخش موردنظر را انتخاب کنید؛ تنظیمات روی صفحه‌ای جدا باز می‌شوند.",13,muted,false);
   settingLink("ظاهر برنامه",light?"تم روشن • تغییر به تم تیره":"تم تیره • تغییر به تم روشن",()->dialog().setTitle("ظاهر برنامه").setSingleChoiceItems(new String[]{"تم روشن","تم تیره"},light?0:1,(d,which)->{d.dismiss();applyAppearance(which==0);}).setNegativeButton("لغو",null).show());
   settingLink("اذان‌گو","شهر، منبع اوقات شرعی، صدا، صفحهٔ اذان و اعلان‌ها",()->openPrayerSettings(true));
   settingLink("ابزارک‌ها و همگام‌سازی","افزودن و تنظیم ظاهر و اندازهٔ ابزارک‌های صفحهٔ اصلی",()->{calendarSettings=false;prayers=false;prayerSettings=false;calendarTools=true;calendarConverter=false;returnToCalendarSettings=true;render();});
 }
 private void openDateTools(){
   calendarConverter=true;conversionMode=0;converted=selected;setConversionInput(selected);render();
 }
 private void setConversionInput(LocalDate day){
   int[] values=CalendarDateTools.parts(day,CalendarDateTools.Kind.values()[conversionMode]);
   for(int i=0;i<3;i++)conversionInput[i]=Integer.toString(values[i]);
 }
 private EditText dateField(LinearLayout line,String title,int index){
   LinearLayout column=vertical();LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,-2,1);lp.setMargins(dp(3),0,dp(3),0);line.addView(column,lp);
   TextView caption=text(column,title,12,muted,true);EditText field=new EditText(this);field.setId(View.generateViewId());caption.setLabelFor(field.getId());
   field.setTextColor(ink);field.setHintTextColor(muted);field.setTextSize(17);field.setTypeface(getResources().getFont(R.font.vazirmatn));field.setGravity(Gravity.CENTER);field.setTextDirection(View.TEXT_DIRECTION_LTR);
   field.setInputType(android.text.InputType.TYPE_CLASS_NUMBER);field.setFilters(new InputFilter[]{new InputFilter.LengthFilter(index==0?4:2)});field.setSingleLine(true);field.setMinHeight(dp(48));field.setPadding(dp(6),dp(5),dp(6),dp(5));field.setBackground(glass(surface,raised,stroke,12));field.setHint(index==0?"سال":index==1?"ماه":"روز");field.setText(conversionInput[index]);column.addView(field);
   field.addTextChangedListener(new android.text.TextWatcher(){public void beforeTextChanged(CharSequence t,int start,int count,int after){}public void onTextChanged(CharSequence t,int start,int before,int count){conversionInput[index]=t.toString();converted=null;if(conversionRefresh!=null)conversionRefresh.run();}public void afterTextChanged(android.text.Editable e){}});
   return field;
 }
 private String conversionSummary(LocalDate day){
   return CalendarPresentation.weekday(day)+"\nشمسی: "+LocalCalendar.fromGregorian(day).label()+"\nمیلادی: "+CalendarPresentation.gregorian(day)+"\nقمری (تقریبی): "+CalendarPresentation.hijri(day);
 }
 private void buildDateTools(){
   conversionRefresh=null;
   LinearLayout form=card();text(form,"تبدیل تاریخ",20,ink,true);
   text(form,"تاریخ را وارد کنید؛ تبدیل شمسی، میلادی و قمری به‌صورت آفلاین انجام می‌شود.",13,muted,false);
   LinearLayout modes=row();form.addView(modes);
   String[] modesLabel={"شمسی","میلادی","قمری"};
   for(int i=0;i<3;i++){final int mode=i;addButton(modes,modesLabel[i],conversionMode==i,()->{if(conversionMode==mode)return;LocalDate day=converted==null?selected:converted;try{CalendarDateTools.parts(day,CalendarDateTools.Kind.values()[mode]);conversionMode=mode;converted=day;setConversionInput(day);render();}catch(DateTimeException|IllegalArgumentException ex){toast("این تاریخ در تقویم قمری محاسباتی در دسترس نیست.");}});}
   LinearLayout fields=row();fields.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);form.addView(fields);dateField(fields,"سال",0);dateField(fields,"ماه",1);dateField(fields,"روز",2);
   text(form,"قمری محاسباتی است و ممکن است با رؤیت هلال یک روز اختلاف داشته باشد.",11,muted,false);
   LinearLayout result=card();text(result,"نتیجهٔ تبدیل و فاصله تا امروز",19,ink,true);
   TextView output=text(result,"",15,ink,false);TextView distance=text(result,"",13,accent,true);
   Runnable refresh=()->{if(converted==null){output.setText("تاریخ معتبر وارد کنید و تبدیل را بزنید.");distance.setText("");return;}output.setText(conversionSummary(converted));long days=CalendarDateTools.daysFromToday(converted,LocalCalendar.today());distance.setText(days==0?"امروز":LocalCalendar.fa(Math.abs(days))+" روز "+(days>0?"مانده تا این تاریخ":"از این تاریخ گذشته"));};
   conversionRefresh=refresh;
   fullButton(form,"تبدیل تاریخ",true,()->{try{converted=CalendarDateTools.parse(CalendarDateTools.Kind.values()[conversionMode],conversionInput);refresh.run();((android.view.inputmethod.InputMethodManager)getSystemService(INPUT_METHOD_SERVICE)).hideSoftInputFromWindow(content.getWindowToken(),0);}catch(DateTimeException|IllegalArgumentException ex){converted=null;output.setText("تاریخ نامعتبر یا خارج از بازهٔ پشتیبانی است؛ روز، ماه و سال را بررسی کنید.");distance.setText("");}});
   fullButton(form,"تاریخ امروز",false,()->{LocalDate day=LocalCalendar.today();try{converted=day;setConversionInput(day);render();}catch(DateTimeException|IllegalArgumentException ex){toast("تاریخ قمری محاسباتی در دسترس نیست.");}});
   fullButton(result,"کپی نتیجه",false,()->{if(converted==null){toast("ابتدا تاریخ را تبدیل کنید.");return;}((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("تبدیل تاریخ",conversionSummary(converted)));toast("نتیجه کپی شد.");});
   fullButton(result,"نمایش در تقویم",false,()->{if(converted==null){toast("ابتدا تاریخ را تبدیل کنید.");return;}selected=converted;calendarConverter=false;calendarAgenda=false;render();});refresh.run();
 }
 private void move(int direction){LocalCalendar.Date d=LocalCalendar.fromGregorian(selected);int y=d.year,m=d.month+direction;if(m<1){m=12;y--;}if(m>12){m=1;y++;}if(y<1300||y>1500)return;selected=LocalCalendar.toGregorian(y,m,1);render();}
 private void buildCalendar(){
   LocalCalendar.Date d=LocalCalendar.fromGregorian(selected);LinearLayout month=card();LinearLayout nav=row();month.addView(nav);
   Button previous=button("قبل",false,()->move(-1));icon(previous,R.drawable.ic_calendar_back,ink);nav.addView(previous,new LinearLayout.LayoutParams(0,-2,1));TextView name=label(LocalCalendar.MONTHS[d.month-1]+" "+LocalCalendar.fa(d.year),18,ink,true);name.setGravity(Gravity.CENTER);nav.addView(name,new LinearLayout.LayoutParams(0,-2,1.3f));Button following=button("بعد",false,()->move(1));icon(following,R.drawable.ic_calendar_forward,ink);nav.addView(following,new LinearLayout.LayoutParams(0,-2,1));
   Button todayButton=button("امروز",false,()->{selected=LocalCalendar.today();render();});icon(todayButton,R.drawable.ic_calendar_date,ink);month.addView(todayButton,new LinearLayout.LayoutParams(-1,-2));
   LinearLayout weekdays=row();month.addView(weekdays);for(String s:new String[]{"ش","ی","د","س","چ","پ","ج"}){TextView t=label(s,12,muted,true);t.setGravity(Gravity.CENTER);weekdays.addView(t,new LinearLayout.LayoutParams(0,dp(27),1));}
   LocalDate first=LocalCalendar.toGregorian(d.year,d.month,1);int lead=(first.getDayOfWeek().getValue()+1)%7,days=LocalCalendar.days(d.year,d.month);
   float fontScale=getResources().getConfiguration().fontScale;
   int diameter=CalendarPresentation.cellDiameter(getResources().getConfiguration().screenWidthDp,fontScale);
   int rowHeight=Math.max(47,diameter+16);
   for(int r=0;r<(lead+days+6)/7;r++){
     LinearLayout week=row();month.addView(week);
     for(int col=0;col<7;col++){
       int number=r*7+col-lead+1;LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,dp(rowHeight),1);lp.setMargins(dp(1),dp(1),dp(1),dp(1));
       if(number<1||number>days){week.addView(new View(this),lp);continue;}
       LocalDate date=LocalCalendar.toGregorian(d.year,d.month,number);LocalCalendar.Date day=LocalCalendar.fromGregorian(date);
       List<OccasionTable.Item> items=occasions.forDate(day);boolean holiday=date.getDayOfWeek()==DayOfWeek.FRIDAY||items.stream().anyMatch(x->x.holiday);
       boolean today=date.equals(LocalCalendar.today()),active=date.equals(selected),hasEntry=false;
       try{hasEntry=!data.entries(date).isEmpty();}catch(IllegalStateException ignored){}
       // A quiet calendar grid: filled selection, outlined today, and one compact event marker.
       LinearLayout cell=vertical();cell.setGravity(Gravity.CENTER);
       int holidayInk=light?0xff8b2136:0xffffb9c7;
       TextView numeral=label(LocalCalendar.fa(number),15,active?onAccent:holiday?holidayInk:ink,true);
       numeral.setGravity(Gravity.CENTER);numeral.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
       if(active||today)numeral.setBackground(circle(active?accent:raised,accent));
       cell.addView(numeral,new LinearLayout.LayoutParams(dp(diameter),dp(diameter)));
       boolean marker=hasEntry||!items.isEmpty();View dot=new View(this);
       dot.setBackground(circle(hasEntry?accent:holiday?holidayInk:muted,Color.TRANSPARENT));
       LinearLayout.LayoutParams dotParams=new LinearLayout.LayoutParams(dp(5),dp(5));dotParams.topMargin=dp(2);cell.addView(dot,dotParams);
       dot.setVisibility(marker?View.VISIBLE:View.INVISIBLE);
       cell.setClickable(true);cell.setFocusable(true);
       cell.setBackground(new RippleDrawable(ColorStateList.valueOf(0x3383e5d3),glass(surface,surface,Color.TRANSPARENT,10),null));
       cell.setContentDescription(day.label()+(today?"، امروز":"")+(active?"، انتخاب‌شده":"")+(holiday?"، تعطیل":"")+(hasEntry?"، رویداد شخصی":"")+(items.isEmpty()?"":"، مناسبت"));
       cell.setOnClickListener(v->{selected=date;render();});week.addView(cell,lp);
     }
   }
   text(month,"● نقطه: رویداد یا مناسبت    قرمز: تعطیل    حلقه: امروز",11,muted,false);
   fullButton(month,"جزئیات و برنامهٔ "+LocalCalendar.fromGregorian(selected).label(),true,()->{calendarAgenda=true;render();});
 }
 private void buildDayAgenda(){LocalCalendar.Date d=LocalCalendar.fromGregorian(selected);
   LinearLayout info=card();text(info,"جزئیات روز",18,ink,true);text(info,CalendarPresentation.weekday(selected)+" • "+d.label(),15,accent,true);
   List<OccasionTable.Item> todayItems=occasions.forDate(d);if(todayItems.isEmpty())text(info,"مناسبت ثبت‌شده‌ای ندارد.",13,muted,false);
   for(OccasionTable.Item item:todayItems)text(info,(item.holiday?"تعطیل رسمی • ":"مناسبت • ")+item.title,14,item.holiday?(light?0xff8b2136:0xffffb9c7):ink,false);
   showDayTimes();
   text(info,d.year==1405||d.year==1406?"مناسبت‌های منتخب تقویم رسمی ۱۴۰۵ و ۱۴۰۶ همراه برنامه؛ تغییرات بعدی نیازمند تطبیق رسمی است.":"بسته معتبر قمری این سال همراه برنامه نیست؛ فقط مناسبت‌های ثابت ملی.",11,muted,false);
   LinearLayout personal=card();text(personal,"برنامهٔ این روز",18,ink,true);
   try{
     List<CalendarPrefs.Entry> entries=data.entries(selected);if(entries.isEmpty())text(personal,"هنوز رویدادی ثبت نشده است.",13,muted,false);
     for(CalendarPrefs.Entry e:entries){fullButton(personal,e.title,false,()->edit(e));}
     fullButton(personal,"⁺ افزودن رویداد یا یادداشت",true,()->edit(null));
   }catch(IllegalStateException corrupt){text(personal,"داده محلی قابل خواندن نیست؛ برای جلوگیری از بازنویسی، ویرایش غیرفعال شد.",13,muted,false);}
 }
 private void showDayTimes(){
   LinearLayout times=card();text(times,"اوقات شرعی • "+data.city().name,17,ink,true);
   text(times,LocalCalendar.fromGregorian(selected).label()+" • "+data.prayerSourceLabel(selected),11,muted,false);
   Map<PrayerTimes.Prayer,Instant> values=data.prayerTimes(selected);
   Optional<PrayerTimes.Next> next=data.nextPrayerDisplay(Instant.now());
   for(int r=0;r<2;r++){
     LinearLayout line=row();times.addView(line);
     for(int col=0;col<3;col++){
       PrayerTimes.Prayer prayer=PrayerTimes.DISPLAY[r*3+col];Instant value=values.get(prayer);
       boolean upcoming=next.map(n->n.prayer==prayer&&n.instant.equals(value)).orElse(false);
       LinearLayout tile=vertical();tile.setGravity(Gravity.CENTER);tile.setPadding(dp(3),dp(7),dp(3),dp(7));
       tile.setBackground(glass(raised,surface,upcoming?accent:stroke,14));
       LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,-2,1);lp.setMargins(dp(2),dp(3),dp(2),dp(3));line.addView(tile,lp);
       TextView name=text(tile,prayer.shortLabel()+(upcoming?" • بعدی":""),11,upcoming?accent:muted,true);name.setGravity(Gravity.CENTER);
       TextView time=text(tile,PrayerTimes.time(value,data.city().zone),17,upcoming?accent:ink,true);time.setGravity(Gravity.CENTER);
     }
   }
   fullButton(times,"تنظیم اذان‌گو و یادآوری",false,()->openPrayerSettings(false));
 }
 private void edit(CalendarPrefs.Entry item){
   LinearLayout fields=vertical();fields.setPadding(dp(18),dp(8),dp(18),dp(8));fields.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
   EditText title=new EditText(this);title.setHint("عنوان");title.setTextColor(ink);title.setHintTextColor(muted);title.setFilters(new InputFilter[]{new InputFilter.LengthFilter(160)});title.setSingleLine(true);fields.addView(title);
   EditText note=new EditText(this);note.setHint("یادداشت");note.setTextColor(ink);note.setHintTextColor(muted);note.setFilters(new InputFilter[]{new InputFilter.LengthFilter(4000)});note.setMinLines(3);fields.addView(note);
   if(item!=null){title.setText(item.title);note.setText(item.note);}
   AlertDialog.Builder b=dialog().setTitle(item==null?"رویداد جدید":item.title).setView(fields).setNegativeButton("لغو",null).setPositiveButton("ذخیره",null);
   if(item!=null)b.setNeutralButton("حذف",(x,n)->dialog().setTitle("این مورد حذف شود؟").setNegativeButton("لغو",null).setPositiveButton("حذف",(q,z)->{try{List<CalendarPrefs.Entry> list=data.entries(selected);list.removeIf(e->e.id.equals(item.id));if(data.save(selected,list)){render();CalendarWidget.updateAll(this);}else toast("ذخیره نشد");}catch(Exception ex){toast("ذخیره نشد");}}).show());
   AlertDialog dlg=b.create();dlg.setOnShowListener(x->dlg.getButton(AlertDialog.BUTTON_POSITIVE).setOnClickListener(v->{
     String t=title.getText().toString().trim();if(t.isEmpty()){title.setError("عنوان لازم است");return;}
     try{List<CalendarPrefs.Entry> list=data.entries(selected);if(item!=null)list.removeIf(e->e.id.equals(item.id));list.add(new CalendarPrefs.Entry(item==null?UUID.randomUUID().toString():item.id,t,note.getText().toString()));
       if(data.save(selected,list)){dlg.dismiss();render();CalendarWidget.updateAll(this);}else toast("ذخیره نشد");
     }catch(Exception ex){toast("ذخیره نشد");}
   }));dlg.show();
 }
 private static final String[] WIDGET_TITLES={"ساعت و تاریخ","اوقات شرعی","مناسبت و یادداشت"};
 private static final String[] WIDGET_HINTS={"نمای سریع تاریخ شمسی و ساعت و مناسبت","زمان‌های نماز و شمارش معکوس تا وقت بعدی","مناسبت امروز و تعداد یادداشت‌های شخصی"};
 private void buildWidgetTools(){
   AppWidgetManager manager=AppWidgetManager.getInstance(this);
   LinearLayout overview=card();text(overview,"ابزارک‌ها و همگام‌سازی",21,ink,true);
   int total=0;for(Class<?> type:CalendarWidget.PROVIDERS)total+=manager.getAppWidgetIds(new ComponentName(this,type)).length;
   text(overview,LocalCalendar.fa(total)+" ابزارک فعال روی صفحهٔ اصلی",14,accent,true);
   text(overview,"نوع دلخواه را انتخاب و پس از افزودن، رنگ و فونت هر ابزارک را جداگانه تنظیم کنید.",13,muted,false);
   for(int i=0;i<WIDGET_TITLES.length;i++)buildWidgetCard(manager,i);
   LinearLayout sync=card();text(sync,"همگام‌سازی و به‌روزرسانی",18,ink,true);
   text(sync,"● آمادهٔ آفلاین",14,accent,true);
   text(sync,"تاریخ، مناسبت‌ها، تنظیمات و یادداشت‌های محلی بدون رایانه کار می‌کنند. ابزارک‌ها از دادهٔ همین گوشی به‌روزرسانی می‌شوند؛ یادداشت‌ها خودکار به رایانه ارسال نمی‌شوند.",12,muted,false);
   fullButton(sync,"به‌روزرسانی همهٔ ابزارک‌های فعال",true,()->{CalendarWidget.updateAll(this);toast("درخواست به‌روزرسانی ابزارک‌ها انجام شد");render();});
 }
 private void buildWidgetCard(AppWidgetManager manager,int index){
   LinearLayout wrapper=card();LinearLayout head=row();wrapper.addView(head);
   TextView badge=label(LocalCalendar.fa(index+1),15,onAccent,true);badge.setGravity(Gravity.CENTER);badge.setBackground(circle(accent,accent));head.addView(badge,new LinearLayout.LayoutParams(dp(35),dp(35)));
   LinearLayout title=vertical();LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,-2,1);lp.setMarginStart(dp(10));head.addView(title,lp);
   text(title,WIDGET_TITLES[index],17,ink,true);text(title,WIDGET_HINTS[index],12,muted,false);
   LinearLayout preview=vertical();preview.setPadding(dp(12),dp(12),dp(12),dp(12));preview.setBackground(glass(light?0xffdfefec:0xff174b55,light?0xfff4fffb:0xff14344b,accent,18));LinearLayout.LayoutParams pp=new LinearLayout.LayoutParams(-1,-2);pp.setMargins(0,dp(10),0,dp(7));wrapper.addView(preview,pp);
   int previewInk=light?0xff143e45:0xfff4fffa;int previewAccent=light?0xff086d68:0xff91e8d7;
   LocalDate today=index==1?LocalDate.now(data.city().zone):LocalCalendar.today();
   text(preview,"پیش‌نمایش • "+LocalCalendar.fromGregorian(today).label(),12,previewAccent,true);
   if(index==0){
     LinearLayout center=row();preview.addView(center);CalendarDial dial=new CalendarDial(this,light?0xffd0ebea:0xff123b50,previewInk,previewAccent);center.addView(dial,new LinearLayout.LayoutParams(dp(64),dp(64)));
     LinearLayout body=vertical();LinearLayout.LayoutParams bp=new LinearLayout.LayoutParams(0,-2,1);bp.setMarginStart(dp(10));center.addView(body,bp);TextClock clock=new TextClock(this);clock.setFormat12Hour("HH:mm");clock.setFormat24Hour("HH:mm");clock.setTimeZone("Asia/Tehran");clock.setTextSize(29);clock.setTextColor(previewInk);clock.setTypeface(getResources().getFont(R.font.vazirmatn),Typeface.BOLD);body.addView(clock);text(body,"ساعت تهران • "+CalendarPresentation.weekday(today),11,previewAccent,false);
   }else if(index==1){
     Map<PrayerTimes.Prayer,Instant> values=data.prayerTimes(today);Optional<PrayerTimes.Next> next=data.nextPrayerDisplay(Instant.now());
     text(preview,next.map(n->n.prayer.label+"  "+PrayerTimes.time(n.instant,data.city().zone)).orElse("اوقات شرعی "+data.city().name),23,previewInk,true);
     LinearLayout times=row();preview.addView(times);
     for(PrayerTimes.Prayer p:new PrayerTimes.Prayer[]{PrayerTimes.Prayer.FAJR,PrayerTimes.Prayer.DHUHR,PrayerTimes.Prayer.MAGHRIB}){
       LinearLayout tile=vertical();tile.setGravity(Gravity.CENTER);LinearLayout.LayoutParams tp=new LinearLayout.LayoutParams(0,-2,1);tp.setMargins(dp(3),dp(2),dp(3),dp(2));times.addView(tile,tp);tile.setPadding(dp(3),dp(5),dp(3),dp(5));tile.setBackground(glass(light?0xffe9f8f6:0xff1d5260,light?0xfff8fffe:0xff153d50,previewAccent,10));TextView name=text(tile,p.shortLabel(),11,previewAccent,false);name.setGravity(Gravity.CENTER);TextView time=text(tile,PrayerTimes.time(values.get(p),data.city().zone),16,previewInk,true);time.setGravity(Gravity.CENTER);
     }
   }else {
     List<OccasionTable.Item> events=occasions.forDate(LocalCalendar.fromGregorian(today));text(preview,events.isEmpty()?"امروز":events.get(0).title,17,previewInk,true);
     int count=0;try{count=data.entries(today).size();}catch(IllegalStateException ignored){}
     text(preview,count==0?"بدون یادداشت شخصی":LocalCalendar.fa(count)+" رویداد شخصی",14,previewAccent,true);
   }
   int[] ids=manager.getAppWidgetIds(new ComponentName(this,CalendarWidget.PROVIDERS[index]));
   text(wrapper,ids.length==0?"هنوز به صفحهٔ اصلی اضافه نشده":LocalCalendar.fa(ids.length)+" نمونهٔ فعال • تنظیم مستقل هر نمونه",12,ids.length==0?muted:accent,true);
   LinearLayout actions=row();wrapper.addView(actions);addButton(actions,"افزودن",true,()->pinWidget(index));
   if(ids.length>0)addButton(actions,"تنظیم ظاهر",false,()->configureWidget(ids));
 }
 private void configureWidget(int[] ids){
   if(ids.length==1){openWidgetConfig(ids[0]);return;}
   String[] options=new String[ids.length];for(int i=0;i<ids.length;i++)options[i]="نمونهٔ "+LocalCalendar.fa(i+1);
   dialog().setTitle("انتخاب ابزارک برای تنظیم ظاهر").setItems(options,(d,i)->openWidgetConfig(ids[i])).setNegativeButton("لغو",null).show();
 }
 private void openWidgetConfig(int id){
   startActivity(new Intent(this,WidgetConfigActivity.class).setAction(AppWidgetManager.ACTION_APPWIDGET_CONFIGURE).putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,id));
 }
 private void pinWidget(int index){
   AppWidgetManager m=AppWidgetManager.getInstance(this);
   if(m.isRequestPinAppWidgetSupported()){
     boolean requested=m.requestPinAppWidget(new ComponentName(this,CalendarWidget.PROVIDERS[index]),null,null);
     toast(requested?"درخواست افزودن ارسال شد؛ در صفحهٔ اصلی تأیید کنید.":"درخواست پذیرفته نشد؛ از ابزارک‌های صفحهٔ اصلی استفاده کنید.");
   }else toast("از صفحهٔ اصلی گوشی، ابزارک‌ها را باز کنید و تقویم H Suite را انتخاب کنید.");
 }
 private void buildPrayers(){
   LinearLayout times=card();LocalDate today=LocalDate.now(data.city().zone);text(times,"اوقات شرعی "+data.city().name,20,ink,true);
   text(times,LocalCalendar.fromGregorian(today).label()+" • "+data.prayerSourceLabel(today),13,accent,true);
   Map<PrayerTimes.Prayer,Instant> values=data.prayerTimes(today);
   Optional<PrayerTimes.Next> next=data.nextPrayerDisplay(Instant.now());
   TextView nextLabel=text(times,next.map(n->"وقت بعدی: "+n.prayer.label+" • "+PrayerTimes.time(n.instant,data.city().zone)).orElse("زمان بعدی قابل محاسبه نیست"),18,accent,true);nextLabel.setPadding(dp(8),dp(8),dp(8),dp(8));nextLabel.setBackground(glass(raised,surface,accent,14));
   for(PrayerTimes.Prayer p:PrayerTimes.Prayer.values()){
     LinearLayout line=row();times.addView(line);TextView name=label(p.label+(data.officialEnabled()&&(p==PrayerTimes.Prayer.ASR||p==PrayerTimes.Prayer.ISHA)?" • تقریبی":""),15,next.map(n->n.prayer==p).orElse(false)?accent:ink,next.map(n->n.prayer==p).orElse(false));line.addView(name,new LinearLayout.LayoutParams(0,dp(44),1));
     TextView time=label(PrayerTimes.time(values.get(p),data.city().zone),16,accent,true);time.setGravity(Gravity.CENTER);line.addView(time,new LinearLayout.LayoutParams(dp(72),-2));
     if(p.alarmable()){Switch sw=new Switch(this);sw.setChecked(data.enabled(p));sw.setContentDescription("یادآوری "+p.label+(p.audioPrayer()?"":"، فقط اعلان"));line.addView(sw,new LinearLayout.LayoutParams(-2,-2));sw.setOnCheckedChangeListener((button,checked)->{
       setPrayerReminder(p,checked);
     });}
   }
   text(times,"منبع هر روز بالا مشخص است؛ فقط زمان‌های دارای جدول معتبر رسمی‌اند. اعلان اختیاری است. طلوع، غروب و نیمه‌شب فقط اعلان دارند و فایل اذان پخش نمی‌شود. صدای اعلان پیش‌فرض است؛ هشدارهای کوتاه و فایل اذان شخصی در تنظیمات قابل انتخاب‌اند.",12,muted,false);
   fullButton(times,"تنظیمات بیشتر اذان‌گو",true,()->openPrayerSettings(false));
 }
 private static String prayerSettingTitle(int page){return switch(page){case 1->"صدا و بلندی";case 2->"صفحهٔ اذان";case 3->"اعلان‌ها";default->"مکان و روش محاسبه";};}
 private void buildPrayerSettings(){
   if(prayerPage<0){
     LinearLayout info=card();text(info,"تنظیمات اذان‌گو",19,ink,true);text(info,"هر تنظیم در صفحه‌ای مستقل باز می‌شود. تغییرها ذخیره می‌شوند.",13,muted,false);
     settingLink("مکان و روش محاسبه","شهر ثابت یا مسافرت، انتخاب منبع رسمی یا تقریبی",()->selectPrayerPage(0));
     settingLink("صدا و بلندی","انتخاب فایل و تنظیم درصد صدا و آزمایش پخش",()->selectPrayerPage(1));
     settingLink("صفحهٔ اختصاصی اذان","نمایش تمام‌صفحه و پیش‌نمایش روز و شب",()->selectPrayerPage(2));
     settingLink("اعلان‌ها","یادآوری هر وقت شرعی و اجازهٔ زمان‌بندی",()->selectPrayerPage(3));
     return;
   }
   LinearLayout section=card();
   switch(prayerPage){case 1->buildPrayerAudio(section);case 2->buildPrayerScreen(section);case 3->buildPrayerNotifications(section);default->buildPrayerMethod(section);}
 }
 private void selectPrayerPage(int page){prayerPage=page;render();}
 private boolean syncOfficial(){return data.officialEnabled()&&data.refreshOfficial(()->{if(!isFinishing()&&!isDestroyed()&&(prayers||calendarAgenda||calendarTools||calendarSettings))render();});}
 private void requestOfficial(){boolean started=syncOfficial();render();toast(started?"در حال بررسی جدول رسمی…":data.prayerSourceLabel(LocalDate.now(data.city().zone)));}
 private void buildPrayerMethod(LinearLayout preferences){
   text(preferences,"مکان و منبع اوقات شرعی",18,ink,true);
   text(preferences,"حالت مکان",15,ink,true);LinearLayout modes=row();preferences.addView(modes);addButton(modes,"ثابت",!data.travelMode(),location::fixed);addButton(modes,"مسافرت",data.travelMode(),location::travel);
   fullButton(preferences,"شهر ثابت: "+data.fixedCity().name,false,location::chooseCity);
   text(preferences,"مکان مؤثر: "+data.city().name+" • منطقه زمانی: "+data.city().zone.getId(),12,accent,true);
   if(data.travelMode()){
     text(preferences,data.travelAvailable()?"موقعیت دریافت شده؛ منطقه زمانی از تنظیمات گوشی خوانده شده است. حداکثر ۲۴ ساعت معتبر است.":"موقعیت تازه یا مجوز مکان در دسترس نیست؛ شهر ثابت استفاده می‌شود.",12,muted,false);
     fullButton(preferences,"به‌روزرسانی موقعیت فعلی",true,location::refresh);
   }
   int current=data.officialEnabled()?2:data.method()==PrayerTimes.Method.JAFARI?1:0;
   String[] methods={"تهران • محاسبهٔ تقریبی آفلاین","جعفری قم • محاسبهٔ تقریبی آفلاین","جدول رسمی دانشگاه تهران • آنلاین و ذخیرهٔ محلی"};
   text(preferences,"منبع زمان‌ها",15,ink,true);
   for(int i=0;i<methods.length;i++){final int choice=i;fullButton(preferences,(i==current?"✓  ":"")+methods[i],i==current,()->{
     data.setMethod(choice==1);data.setOfficialEnabled(choice==2);PrayerAlarm.schedule(this);CalendarWidget.updateAll(this);render();syncOfficial();
   });}
   text(preferences,"روش تهران از زاویه فجر ۱۷٫۷° و مغرب ۴٫۵° استفاده می‌کند و روش جعفری به‌ترتیب ۱۶° و ۴°. عشا ۱۴° یک فرض محاسباتی است؛ نام روش تهران به معنی انتخاب شهر تهران نیست.",12,muted,false);
   if(data.officialEnabled()){
     text(preferences,data.prayerSourceLabel(LocalDate.now(data.city().zone)),14,accent,true);
     text(preferences,"منبع رسمی، فایل سالانهٔ مراکز استان‌ها است. در نسخه‌های ۱۵ و جدیدتر سیستم‌عامل، برنامه پس از دریافت معتبر برای شهر و روز انتخابی، بدون اینترنت نیز از همان جدول استفاده می‌کند. در مکان پشتیبانی‌نشده یا جدول ناموجود، محاسبهٔ تقریبی به‌وضوح مشخص است. وقت عصر و عشا در جدول رسمی نیستند.",12,muted,false);
     fullButton(preferences,"دریافت یا بازبینی جدول رسمی",true,this::requestOfficial);
   }
   fullButton(preferences,"منبع رسمی مرکز تقویم",false,()->{try{startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse("https://calendar.ut.ac.ir/")));}catch(ActivityNotFoundException ex){toast("مرورگر در دسترس نیست");}});
   text(preferences,"حالت ثابت با محاسبهٔ محلی بدون مجوز مکان، اینترنت یا رایانه کار می‌کند. حالت مسافرت فقط با درخواست شما موقعیت گوشی را می‌خواند و روی خود گوشی به‌روزرسانی می‌کند؛ هیچ ردیابی پس‌زمینه‌ای ندارد. زمان‌های ناموجود در عرض‌های جغرافیایی بالا با خط تیره نمایش می‌یابند.",12,muted,false);
 }
 private void buildPrayerAudio(LinearLayout preferences){
   text(preferences,"صدای اذان و بلندی پخش",18,ink,true);
   text(preferences,"صدای یادآوری",15,ink,true);
   for(int i=0;i<PrayerSound.LABELS.length;i++){final int choice=i;fullButton(preferences,(i==data.audioChoice()?"✓  ":"")+PrayerSound.LABELS[i],i==data.audioChoice(),()->{
     if(choice==data.audioChoice())return;
     if(choice==PrayerSound.LOCAL&&data.audioUri().isEmpty())pickAudio();else{stopService(new Intent(this,PrayerAudioService.class));data.setAudioChoice(choice);PrayerAlarm.schedule(this);render();}
   });}
   text(preferences,"سه صدای پیش‌فرض، هشدارهای کوتاه اصیل هستند؛ ضبط اذان واقعی نیستند. برای اذان واقعی، فایل شخصی خود را انتخاب کنید. پس از انتخاب، کلید پخش هنگام اذان را روشن کنید.",12,muted,false);
   fullButton(preferences,data.audioUri().isEmpty()?"انتخاب فایل اذان شخصی":"تغییر فایل اذان شخصی",false,this::pickAudio);
   if(!data.hasAudio())fullButton(preferences,"فعال‌سازی هشدار ملایم هنگام اذان",true,()->{data.setAudioChoice(1);data.setAudioEnabled(true);PrayerAlarm.schedule(this);render();});
   if(data.hasAudio()){
     Switch playback=new Switch(this);playback.setText("پخش صدای انتخابی هنگام یادآوری نماز");playback.setTextColor(ink);playback.setChecked(data.audioEnabled());preferences.addView(playback);
     playback.setOnCheckedChangeListener((v,b)->{data.setAudioEnabled(b);if(!b)stopService(new Intent(this,PrayerAudioService.class));PrayerAlarm.schedule(this);});
     fullButton(preferences,"تست پخش صدا (حداکثر ۳۰ ثانیه)",false,()->{
       String reason=PrayerAudioService.blockReason(this);
       if(!reason.isEmpty()){PrayerAlarm.recordStatus(this,reason);toast(reason);render();return;}
       if(!PrayerAlarm.notificationAllowed(this)){toast("مجوز اعلان لازم است");return;}
       try{startForegroundService(new Intent(this,PrayerAudioService.class).setAction("preview"));}catch(RuntimeException ex){toast("اجرای پخش در دسترس نیست");}
     });
     fullButton(preferences,"توقف پخش",false,()->stopService(new Intent(this,PrayerAudioService.class)));
   }
   if(!data.audioUri().isEmpty())fullButton(preferences,"پاک کردن فایل انتخابی",false,()->{releaseAudioPermission(data.audioUri());data.setAudioUri("");stopService(new Intent(this,PrayerAudioService.class));PrayerAlarm.schedule(this);render();});
   if(!PrayerAlarm.exactAllowed(this))text(preferences,"برای آغاز مطمئن پخش در پس‌زمینه، در بخش اعلان و یادآوری اجازهٔ زمان‌بندی دقیق را بررسی کنید. تغییر مجوز تنها با انتخاب شما انجام می‌شود.",13,accent,true);
   text(preferences,"صدای انتخابی از کانال مستقل هشدار گوشی (Alarm) حداکثر ۳ دقیقه پخش می‌شود؛ حتی در حالت زنگ بی‌صدا یا لرزش، اگر صدای هشدار روشن و در تنظیم مزاحم نشوید مجاز باشد. هنگام موسیقی یا تماس پخش متوقف می‌شود. صدای گوشی یا تنظیم مزاحم نشوید تغییر نمی‌کند.",12,muted,false);
   String last=data.prefs.getString("lastPrayerAudioStatus","");
   if(!last.isEmpty())text(preferences,"آخرین وضعیت: "+last,13,muted,true);
   AudioManager audio=getSystemService(AudioManager.class);
   text(preferences,"بلندی صدای هشدار: "+LocalCalendar.fa(audio.getStreamVolume(AudioManager.STREAM_ALARM))+" / "+LocalCalendar.fa(audio.getStreamMaxVolume(AudioManager.STREAM_ALARM)),13,accent,true);
   int current=PrayerAlertPolicy.volumePercent(data.prefs.getInt("prayerVolumePercent",100));
   TextView volume=text(preferences,"بلندی صدای اذان‌گو: "+LocalCalendar.fa(current)+"٪",15,accent,true);
   SeekBar slider=new SeekBar(this);slider.setMax(100);slider.setProgress(current);slider.setContentDescription("بلندی صدای پخش اذان‌گو، از صفر تا صد درصد");slider.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);
   slider.setProgressTintList(ColorStateList.valueOf(accent));slider.setThumbTintList(ColorStateList.valueOf(accent));preferences.addView(slider,new LinearLayout.LayoutParams(-1,dp(48)));
   slider.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
     public void onProgressChanged(SeekBar bar,int value,boolean fromUser){if(fromUser){data.prefs.edit().putInt("prayerVolumePercent",value).apply();volume.setText("بلندی صدای اذان‌گو: "+LocalCalendar.fa(value)+"٪");}}
     public void onStartTrackingTouch(SeekBar bar){} public void onStopTrackingTouch(SeekBar bar){}
   });
   text(preferences,"این درصد فقط صدای اذان‌گو را نسبت به بلندی هشدار گوشی تغییر می‌دهد. صفر یعنی پخش بی‌صدا؛ تنظیم سراسری گوشی تغییر نمی‌کند.",12,muted,false);
   fullButton(preferences,"تنظیم بلندی صدای هشدار گوشی",false,()->startActivity(new Intent(Settings.ACTION_SOUND_SETTINGS)));
 }
 private void buildPrayerScreen(LinearLayout preferences){
   text(preferences,"صفحهٔ اختصاصی اذان",18,ink,true);
   Switch screen=new Switch(this);screen.setText("صفحه اختصاصی هنگام اذان");screen.setTextColor(ink);screen.setChecked(data.prefs.getBoolean("prayerFullScreen",true));preferences.addView(screen);
   screen.setOnCheckedChangeListener((v,b)->{data.prefs.edit().putBoolean("prayerFullScreen",b).apply();render();});
   text(preferences,PrayerAlarm.fullScreenAllowed(this)?"مجوز تمام‌صفحه فعال است. وقتی گوشی قفل باشد، اندروید می‌تواند صفحهٔ اذان را باز کند؛ هنگام استفاده از گوشی ممکن است فقط اعلان برجسته نشان دهد.":"مجوز نمایش تمام‌صفحه هنوز فعال نیست؛ اعلان را لمس کنید تا صفحهٔ اذان باز شود.",12,muted,false);
   if(Build.VERSION.SDK_INT>=34&&!PrayerAlarm.fullScreenAllowed(this))fullButton(preferences,"اجازهٔ نمایش صفحه اذان",false,()->{try{startActivity(new Intent(Settings.ACTION_MANAGE_APP_USE_FULL_SCREEN_INTENT,Uri.parse("package:"+getPackageName())));}catch(ActivityNotFoundException ex){toast("تنظیم در این دستگاه در دسترس نیست");}});
   LinearLayout previews=row();preferences.addView(previews);
   addButton(previews,"پیش‌نمایش روز",true,()->previewPrayer(PrayerTimes.Prayer.DHUHR));
   addButton(previews,"پیش‌نمایش شب",false,()->previewPrayer(PrayerTimes.Prayer.MAGHRIB));
 }
 private void previewPrayer(PrayerTimes.Prayer prayer){
   Instant time=data.prayerTimes(LocalDate.now(data.city().zone)).get(prayer);
   startActivity(new Intent(this,PrayerAlertActivity.class).putExtra("prayer",prayer.name()).putExtra("when",time==null?System.currentTimeMillis():time.toEpochMilli()).putExtra("preview",true));
 }
 private void buildPrayerNotifications(LinearLayout preferences){
   text(preferences,"اعلان و یادآوری اوقات شرعی",18,ink,true);
   text(preferences,"برای هر وقت، یادآوری را جداگانه فعال یا غیرفعال کنید.",13,muted,false);
   for(PrayerTimes.Prayer p:PrayerTimes.Prayer.values()){
     Switch sw=new Switch(this);sw.setText(p.label+(p.audioPrayer()?"":" • فقط اعلان"));sw.setTextColor(ink);sw.setChecked(data.enabled(p));preferences.addView(sw,new LinearLayout.LayoutParams(-1,-2));sw.setMinHeight(dp(48));
     sw.setOnCheckedChangeListener((button,checked)->setPrayerReminder(p,checked));
   }
   text(preferences,PrayerAlarm.notificationAllowed(this)?"اعلان‌ها: مجاز":"اعلان‌ها: غیرفعال / مجوز داده نشده",13,muted,true);
   fullButton(preferences,"تنظیم اعلان‌ها",false,()->{Intent intent=new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Settings.EXTRA_APP_PACKAGE,getPackageName());startActivity(intent);});
   text(preferences,PrayerAlarm.exactAllowed(this)?"زمان‌بندی دقیق: مجاز":"زمان‌بندی تقریبی: در حالت کم‌مصرف ممکن است تأخیر داشته باشد",12,muted,false);
   if(Build.VERSION.SDK_INT>=31&&!PrayerAlarm.exactAllowed(this))fullButton(preferences,"اجازه زمان‌بندی دقیق (اختیاری)",false,()->{try{startActivity(new Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM,Uri.parse("package:"+getPackageName())));}catch(ActivityNotFoundException ex){toast("این تنظیم در دسترس نیست");}});
 }
 private void setPrayerReminder(PrayerTimes.Prayer p,boolean checked){
   data.setEnabled(p,checked);
   if(checked&&Build.VERSION.SDK_INT>=33&&checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS},NOTIFY_CODE);
   PrayerAlarm.schedule(this);CalendarWidget.updateAll(this);
 }
 private void pickAudio(){Intent pick=new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("audio/*").addCategory(Intent.CATEGORY_OPENABLE).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION);try{startActivityForResult(pick,AUDIO_PICK);}catch(ActivityNotFoundException ex){toast("انتخاب فایل در دسترس نیست");}}
 private void releaseAudioPermission(String value){if(value.isEmpty())return;try{getContentResolver().releasePersistableUriPermission(Uri.parse(value),Intent.FLAG_GRANT_READ_URI_PERMISSION);}catch(SecurityException ignored){}}
 @Override protected void onActivityResult(int request,int result,Intent returned){
   super.onActivityResult(request,result,returned);
   if(request!=AUDIO_PICK||result!=RESULT_OK||returned==null||returned.getData()==null)return;
   Uri uri=returned.getData();
   try{
     if(!"content".equals(uri.getScheme()))throw new SecurityException("invalid URI");
     getContentResolver().takePersistableUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION);
     if(!data.audioUri().equals(uri.toString()))releaseAudioPermission(data.audioUri());
     data.setAudioUri(uri.toString());stopService(new Intent(this,PrayerAudioService.class));PrayerAlarm.schedule(this);toast(data.audioEnabled()?"فایل تغییر کرد؛ پخش خودکار فعال ماند.":"فایل انتخاب شد؛ پخش خودکار هنوز خاموش است.");render();
   }catch(SecurityException ex){toast("مجوز دسترسی پایدار به فایل داده نشد.");}
 }
 private void toast(String s){Toast.makeText(this,s,Toast.LENGTH_LONG).show();}
 @Override public void onRequestPermissionsResult(int request,String[] perms,int[] grants){super.onRequestPermissionsResult(request,perms,grants);if(request==PrayerLocationChooser.REQUEST&&location!=null){location.permissionResult();return;}if(request==NOTIFY_CODE){PrayerAlarm.schedule(this);if(!PrayerAlarm.notificationAllowed(this))toast("مجوز اعلان داده نشد؛ هیچ یادآوری پخش نمی‌شود.");render();}}
}
