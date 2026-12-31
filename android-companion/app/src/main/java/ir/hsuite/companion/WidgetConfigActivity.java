package ir.hsuite.companion;
import android.app.*;
import android.appwidget.*;
import android.content.*;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.view.*;
import android.widget.*;

/** Standard Android widget configuration flow: only IDs belonging to this package. */
public final class WidgetConfigActivity extends Activity {
 private int id;private WidgetStyle value;private TextView previewDate,previewClock,previewDetail;private LinearLayout preview;
 private boolean light;private Spinner colors,fonts;private Switch compact;
 private int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 @Override public void onCreate(Bundle state){light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);setTheme(light?android.R.style.Theme_Material_Light_NoActionBar:android.R.style.Theme_Material_NoActionBar);super.onCreate(state);setResult(RESULT_CANCELED);
  id=getIntent().getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,AppWidgetManager.INVALID_APPWIDGET_ID);if(id<=0||!owned()){finish();return;}
  light=getSharedPreferences("MainActivity",MODE_PRIVATE).getBoolean("light",false);value=new WidgetStylePrefs(this).get(id);if(state!=null)value=new WidgetStyle(state.getInt("palette",value.palette),state.getInt("font",value.font),state.getBoolean("dense",value.dense));
  ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);LinearLayout page=new LinearLayout(this);page.setOrientation(LinearLayout.VERTICAL);page.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);page.setPadding(dp(20),dp(20),dp(20),dp(24));page.setBackgroundColor(light?0xffedf6f4:0xff101e32);scroll.addView(page,new ScrollView.LayoutParams(-1,-2));
  int ink=light?0xff17334c:0xfff3f9ff;TextView title=text(page,"ظاهر ابزارک",24,ink,true);title.setPadding(0,0,0,dp(6));text(page,"این تنظیمات فقط روی همین ابزارک اعمال می‌شوند.",14,ink,false);
  preview=new LinearLayout(this);preview.setOrientation(LinearLayout.VERTICAL);preview.setGravity(Gravity.CENTER);preview.setPadding(dp(14),dp(12),dp(14),dp(12));LinearLayout.LayoutParams pv=new LinearLayout.LayoutParams(-1,-2);pv.setMargins(0,dp(16),0,dp(16));page.addView(preview,pv);
  previewDate=text(preview,"شنبه، ۱۴ دی",17,ink,true);previewClock=text(preview,"۱۲:۳۰",36,ink,true);previewDetail=text(preview,"اذان ظهر • ۱۲:۱۲",14,ink,true);for(TextView t:new TextView[]{previewDate,previewClock,previewDetail})t.setGravity(Gravity.CENTER);
  text(page,"رنگ‌بندی",16,ink,true);colors=spinner(page,WidgetStyle.PALETTES,value.palette);text(page,"فونت",16,ink,true);fonts=spinner(page,WidgetStyle.FONTS,value.font);compact=new Switch(this);compact.setText("چینش فشرده");compact.setTextColor(ink);compact.setChecked(value.dense);compact.setMinHeight(dp(48));page.addView(compact);
  AdapterView.OnItemSelectedListener changed=new AdapterView.OnItemSelectedListener(){@Override public void onItemSelected(AdapterView<?> p,View v,int position,long row){refresh();}@Override public void onNothingSelected(AdapterView<?> p){}};colors.setOnItemSelectedListener(changed);fonts.setOnItemSelectedListener(changed);compact.setOnCheckedChangeListener((b,c)->refresh());
  Button save=new Button(this);save.setText("ذخیره ظاهر");save.setAllCaps(false);save.setMinHeight(dp(48));page.addView(save);save.setOnClickListener(v->{if(!owned()){finish();return;}refresh();new WidgetStylePrefs(this).save(id,value);CalendarWidget.update(this,AppWidgetManager.getInstance(this),id);setResult(RESULT_OK,new Intent().putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID,id));finish();});
  Button reset=new Button(this);reset.setText("بازگشت به پیش‌فرض");reset.setAllCaps(false);reset.setMinHeight(dp(48));page.addView(reset);reset.setOnClickListener(v->{colors.setSelection(0);fonts.setSelection(0);compact.setChecked(false);refresh();});
  Button close=new Button(this);close.setText("لغو");close.setAllCaps(false);page.addView(close);close.setOnClickListener(v->finish());
  if(android.os.Build.VERSION.SDK_INT>=30)scroll.setOnApplyWindowInsetsListener((view,insets)->{android.graphics.Insets bars=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());view.setPadding(bars.left,bars.top,bars.right,bars.bottom);return insets;});else scroll.setFitsSystemWindows(true);setContentView(scroll);scroll.requestApplyInsets();refresh();
 }
 private boolean owned(){AppWidgetProviderInfo info=AppWidgetManager.getInstance(this).getAppWidgetInfo(id);if(info==null||!getPackageName().equals(info.provider.getPackageName()))return false;for(Class<?> provider:CalendarWidget.PROVIDERS)if(provider.getName().equals(info.provider.getClassName()))return true;return false;}
 private TextView text(LinearLayout parent,String value,int sp,int color,boolean bold){TextView t=new TextView(this);t.setText(value);t.setTextSize(sp);t.setTextColor(color);if(bold)t.setTypeface(Typeface.DEFAULT,Typeface.BOLD);parent.addView(t,new LinearLayout.LayoutParams(-1,-2));return t;}
 private Spinner spinner(LinearLayout page,String[] options,int selected){Spinner t=new Spinner(this);ArrayAdapter<String> a=new ArrayAdapter<>(this,android.R.layout.simple_spinner_item,options);a.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);t.setAdapter(a);t.setSelection(selected);t.setMinimumHeight(dp(48));page.addView(t,new LinearLayout.LayoutParams(-1,dp(52)));return t;}
 private void refresh(){if(compact==null||colors==null||fonts==null||preview==null)return;value=new WidgetStyle(colors.getSelectedItemPosition(),fonts.getSelectedItemPosition(),compact.isChecked());WidgetStyle.Colors c=value.colors(light);GradientDrawable shape=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{c.top,c.bottom});shape.setCornerRadius(dp(24));shape.setStroke(dp(1),c.stroke);preview.setBackground(shape);Typeface type=switch(value.font){case 1->getResources().getFont(R.font.vazirmatn);case 2->getResources().getFont(R.font.estedad);case 3->getResources().getFont(R.font.notonaskharabic);default->Typeface.DEFAULT;};for(TextView t:new TextView[]{previewDate,previewClock,previewDetail}){t.setTypeface(type,Typeface.BOLD);t.setTextColor(c.ink);}previewClock.setTextSize(value.fontSize(value.dense?26:36));previewDate.setTextSize(value.fontSize(value.dense?13:17));previewDetail.setTextColor(c.accent);previewDetail.setVisibility(value.dense?View.GONE:View.VISIBLE);}
 @Override public void onSaveInstanceState(Bundle state){super.onSaveInstanceState(state);if(value!=null){state.putInt("palette",value.palette);state.putInt("font",value.font);state.putBoolean("dense",value.dense);}}
}
