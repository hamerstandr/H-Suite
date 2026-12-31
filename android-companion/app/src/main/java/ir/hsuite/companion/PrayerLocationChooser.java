package ir.hsuite.companion;

import android.Manifest;
import android.app.*;
import android.content.pm.PackageManager;
import android.location.*;
import android.os.*;
import android.text.*;
import android.view.*;
import android.widget.*;
import java.time.ZoneId;
import java.util.*;

/** User-triggered, foreground-only location picker. No remote request, geocoder or background location. */
final class PrayerLocationChooser {
 static final int REQUEST=85;
 private final Activity activity;private final CalendarPrefs data;private final Runnable changed;private final boolean light;
 private LocationManager manager;private LocationListener listener;private Handler handler=new Handler(Looper.getMainLooper());
 private static volatile List<PrayerPlaces.Place> catalog;
 private final Runnable timeout=this::onTimeout;
 private void onTimeout(){cancel();message("موقعیت تازه دریافت نشد؛ شهر ثابت یا آخرین موقعیت تازهٔ مجاز استفاده می‌شود.");changed.run();}
 PrayerLocationChooser(Activity activity,CalendarPrefs data,boolean light,Runnable changed){this.activity=activity;this.data=data;this.light=light;this.changed=changed;}
 private int dp(int n){return Math.round(n*activity.getResources().getDisplayMetrics().density);}
 private AlertDialog.Builder dialog(){return new AlertDialog.Builder(activity,light?android.R.style.Theme_Material_Light_Dialog_Alert:android.R.style.Theme_Material_Dialog_Alert);}
 private void message(String text){if(!activity.isFinishing()&&!activity.isDestroyed())Toast.makeText(activity,text,Toast.LENGTH_LONG).show();}
 void chooseCity(){
  LinearLayout box=new LinearLayout(activity);box.setOrientation(LinearLayout.VERTICAL);box.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);box.setPadding(dp(14),dp(8),dp(14),dp(4));
  LinearLayout tabs=new LinearLayout(activity);tabs.setOrientation(LinearLayout.HORIZONTAL);box.addView(tabs);
  Button iran=new Button(activity),world=new Button(activity);iran.setText("شهرهای ایران");world.setText("سایر کشورها");iran.setAllCaps(false);world.setAllCaps(false);tabs.addView(iran,new LinearLayout.LayoutParams(0,dp(48),1));tabs.addView(world,new LinearLayout.LayoutParams(0,dp(48),1));
  EditText field=new EditText(activity);field.setSingleLine(true);field.setHint("جست‌وجو: شهر یا کشور");field.setContentDescription("جست‌وجوی شهر یا کشور");field.setFilters(new InputFilter[]{new InputFilter.LengthFilter(80)});box.addView(field,new LinearLayout.LayoutParams(-1,dp(48)));
  TextView status=new TextView(activity);status.setText("در حال خواندن فهرست آفلاین…");status.setPadding(dp(4),dp(6),dp(4),dp(6));box.addView(status);TextView attribution=new TextView(activity);attribution.setText("دادهٔ شهرها: GeoNames • CC BY 4.0");attribution.setTextSize(11);box.addView(attribution);status.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
  ListView list=new ListView(activity);int h=Math.max(110,Math.min(300,activity.getResources().getConfiguration().screenHeightDp-270));box.addView(list,new LinearLayout.LayoutParams(-1,dp(h)));
  AlertDialog d=dialog().setTitle("انتخاب شهر ثابت").setView(box).setNegativeButton("لغو",null).create();
  final boolean[] tab={data.fixedCity().zone.equals(ir.hsuite.companion.LocalCalendar.IRAN)};final java.util.concurrent.atomic.AtomicReference<List<PrayerPlaces.Place>> rows=new java.util.concurrent.atomic.AtomicReference<>(Collections.emptyList());
  Runnable render=()->{
    iran.setEnabled(!tab[0]);world.setEnabled(tab[0]);List<PrayerPlaces.Place> entries=catalog;if(entries==null)return;
    rows.set(PrayerPlaces.find(entries,tab[0],field.getText().toString(),100));
    String[] labels=rows.get().stream().map(PrayerPlaces.Place::label).toArray(String[]::new);list.setAdapter(new ArrayAdapter<>(activity,android.R.layout.simple_list_item_1,labels));
    status.setText(labels.length==0?"موردی پیدا نشد.":labels.length>=100?"۱۰۰ نتیجهٔ اول؛ برای دقت بیشتر جست‌وجو کنید.":labels.length+" نتیجه • آفلاین");
  };
  iran.setOnClickListener(v->{tab[0]=true;render.run();});world.setOnClickListener(v->{tab[0]=false;render.run();});
  field.addTextChangedListener(new TextWatcher(){public void beforeTextChanged(CharSequence s,int st,int c,int a){}public void onTextChanged(CharSequence s,int st,int b,int c){render.run();}public void afterTextChanged(Editable e){}});
  list.setOnItemClickListener((a,v,position,id)->{if(position>=0&&position<rows.get().size()){cancel();data.setFixedCity(rows.get().get(position).city);d.dismiss();changed.run();}});
  d.show();d.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);render.run();
  if(catalog==null)new Thread(()->{try{List<PrayerPlaces.Place> loaded=PrayerPlaces.read(activity.getAssets().open("prayer_places.tsv"));catalog=loaded;activity.runOnUiThread(()->{if(d.isShowing()&&!activity.isFinishing())render.run();});}catch(Exception e){activity.runOnUiThread(()->{if(d.isShowing())status.setText("فهرست در دسترس نیست؛ شهر ذخیره‌شده تغییر نکرد.");});}},"prayer-city-index").start();
 }
 void fixed(){cancel();data.setTravelMode(false);changed.run();}
 void travel(){data.setTravelMode(true);changed.run();refresh();}
 void refresh(){
  if(!data.travelMode())return;
  if(!data.locationPermitted()){activity.requestPermissions(new String[]{Manifest.permission.ACCESS_FINE_LOCATION,Manifest.permission.ACCESS_COARSE_LOCATION},REQUEST);return;}
  locate();
 }
 void permissionResult(){if(data.travelMode()&&data.locationPermitted())locate();else {message("مجوز مکان داده نشد؛ شهر ثابت استفاده می‌شود.");changed.run();}}
 void cancel(){if(listener!=null&&manager!=null)try{manager.removeUpdates(listener);}catch(RuntimeException ignored){}listener=null;handler.removeCallbacks(timeout);}
 private void locate(){
  cancel();if(!data.travelMode()||!data.locationPermitted()||activity.isFinishing()||activity.isDestroyed())return;
  manager=activity.getSystemService(LocationManager.class);if(manager==null){message("سرویس مکان در دسترس نیست.");return;}
  boolean fine=activity.checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)==PackageManager.PERMISSION_GRANTED;String provider=null;
  try{if(fine&&manager.isProviderEnabled(LocationManager.GPS_PROVIDER))provider=LocationManager.GPS_PROVIDER;else if(manager.isProviderEnabled(LocationManager.NETWORK_PROVIDER))provider=LocationManager.NETWORK_PROVIDER;}catch(RuntimeException ignored){}
  if(provider==null){message("مکان‌یابی گوشی خاموش است؛ شهر ثابت یا آخرین موقعیت تازه استفاده می‌شود.");changed.run();return;}
  message("در حال دریافت موقعیت فعلی؛ تا ۳۰ ثانیه. مختصات فقط روی گوشی ذخیره می‌شود.");
  listener=new LocationListener(){@Override public void onLocationChanged(Location l){if(listener!=this)return;cancel();if(!data.travelMode()||!data.locationPermitted()||l==null||!PrayerLocationPolicy.validCoordinates(l.getLatitude(),l.getLongitude())||l.getElapsedRealtimeNanos()<=0||SystemClock.elapsedRealtimeNanos()-l.getElapsedRealtimeNanos()>60_000_000_000L||l.getElapsedRealtimeNanos()>SystemClock.elapsedRealtimeNanos()){message("موقعیت تازه و معتبر در دسترس نیست.");changed.run();return;}
     // The device timezone is visible in settings; no location lookup leaves the phone.
     data.saveTravel(new PrayerTimes.City("موقعیت فعلی",l.getLatitude(),l.getLongitude(),ZoneId.systemDefault()),System.currentTimeMillis());message("موقعیت تازه ذخیره شد.");changed.run();}
    @Override public void onProviderDisabled(String p){if(listener==this)timeout.run();}
    @Override public void onProviderEnabled(String p){}@Override public void onStatusChanged(String p,int s,Bundle b){} };
  try{manager.requestSingleUpdate(provider,listener,Looper.getMainLooper());handler.postDelayed(timeout,30000);}catch(RuntimeException ex){cancel();message("دریافت موقعیت ممکن نیست؛ انتخاب ثابت حفظ شد.");changed.run();}
 }
}
