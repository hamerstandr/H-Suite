package ir.hsuite.companion;
import android.content.*;
import android.Manifest;
import android.content.pm.PackageManager;
import java.time.LocalDate;
import java.time.ZoneId;
import java.io.*;
import java.util.*;
import org.json.*;

final class CalendarPrefs {
 final SharedPreferences prefs;private final Context context;
 CalendarPrefs(Context c){context=c;prefs=c.getSharedPreferences("local_calendar_v1",Context.MODE_PRIVATE);}
 boolean locationPermitted(){return context.checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION)==PackageManager.PERMISSION_GRANTED||context.checkSelfPermission(Manifest.permission.ACCESS_COARSE_LOCATION)==PackageManager.PERMISSION_GRANTED;}
 private PrayerTimes.City readCity(String prefix){try{return new PrayerTimes.City(prefs.getString(prefix+"Name",""),Double.parseDouble(prefs.getString(prefix+"Lat","NaN")),Double.parseDouble(prefs.getString(prefix+"Lon","NaN")),ZoneId.of(prefs.getString(prefix+"Zone","")));}catch(RuntimeException invalid){return null;}}
 private SharedPreferences.Editor writeCity(SharedPreferences.Editor e,String prefix,PrayerTimes.City c){return e.putString(prefix+"Name",c.name).putString(prefix+"Lat",Double.toString(c.latitude)).putString(prefix+"Lon",Double.toString(c.longitude)).putString(prefix+"Zone",c.zone.getId());}
 PrayerTimes.City fixedCity(){PrayerTimes.City stored=readCity("fixed");return stored==null?PrayerTimes.CITIES[cityIndex()]:stored;}
 boolean travelMode(){return prefs.getBoolean("travelMode",false);}
 long travelMeasured(){return prefs.getLong("travelMeasured",0);}
 boolean travelAvailable(){return readCity("travel")!=null&&PrayerLocationPolicy.usable(travelMode(),locationPermitted(),travelMeasured(),System.currentTimeMillis());}
 PrayerTimes.City city(){return PrayerLocationPolicy.choose(fixedCity(),readCity("travel"),travelMode(),locationPermitted(),travelMeasured(),System.currentTimeMillis());}
 void setFixedCity(PrayerTimes.City c){writeCity(prefs.edit(),"fixed",c).apply();setTravelMode(false);}
 void setTravelMode(boolean enabled){SharedPreferences.Editor e=prefs.edit().putBoolean("travelMode",enabled);if(!enabled)e.remove("travelName").remove("travelLat").remove("travelLon").remove("travelZone").remove("travelMeasured");e.apply();}
 void saveTravel(PrayerTimes.City c,long measured){if(travelMode()&&locationPermitted())writeCity(prefs.edit(),"travel",c).putLong("travelMeasured",measured).apply();}

 int cityIndex(){return Math.max(0,Math.min(PrayerTimes.CITIES.length-1,prefs.getInt("city",0)));}
 PrayerTimes.Method method(){return prefs.getBoolean("jafari",false)?PrayerTimes.Method.JAFARI:PrayerTimes.Method.TEHRAN;}
 void setCity(int i){if(i<0||i>=PrayerTimes.CITIES.length)return;prefs.edit().putInt("city",i).remove("fixedName").remove("fixedLat").remove("fixedLon").remove("fixedZone").apply();setTravelMode(false);}
 void setMethod(boolean j){prefs.edit().putBoolean("jafari",j).apply();}
 String audioUri(){return prefs.getString("audioUri","");}
 boolean audioEnabled(){return !audioUri().isEmpty()&&prefs.getBoolean("audioEnabled",false);}
 void setAudioUri(String uri){prefs.edit().putString("audioUri",uri).putBoolean("audioEnabled",false).apply();}
 void setAudioEnabled(boolean value){prefs.edit().putBoolean("audioEnabled",value&&!audioUri().isEmpty()).apply();}
 boolean enabled(PrayerTimes.Prayer p){return p.alarmable()&&prefs.getBoolean("reminder_"+p.name(),false);}
 Set<PrayerTimes.Prayer> enabled(){Set<PrayerTimes.Prayer> result=EnumSet.noneOf(PrayerTimes.Prayer.class);for(PrayerTimes.Prayer p:PrayerTimes.Prayer.values())if(enabled(p))result.add(p);return result;}
 void setEnabled(PrayerTimes.Prayer p,boolean v){if(p.alarmable())prefs.edit().putBoolean("reminder_"+p.name(),v).apply();}
 static final class Entry{ final String id,title,note; Entry(String i,String t,String n){id=i;title=t;note=n;} }
 List<Entry> entries(LocalDate date){
   List<Entry> result=new ArrayList<>();try{
     JSONArray a=new JSONArray(prefs.getString("day_"+date,"[]"));
     for(int i=0;i<a.length()&&i<100;i++){JSONObject j=a.getJSONObject(i);result.add(new Entry(j.getString("id"),j.getString("title"),j.optString("note")));}
   }catch(JSONException|ClassCastException ex){throw new IllegalStateException("Local data invalid",ex);}return result;
 }
 boolean save(LocalDate day,List<Entry> values){
   if(values.size()>100)return false;
   try{JSONArray a=new JSONArray();Set<String> ids=new HashSet<>();for(Entry e:values){
     if(e.id.isEmpty()||!ids.add(e.id)||e.title.trim().isEmpty()||e.title.length()>160||e.note.length()>4000)return false;
     JSONObject j=new JSONObject();j.put("id",e.id);j.put("title",e.title);j.put("note",e.note);a.put(j);
   }return prefs.edit().putString("day_"+day,a.toString()).commit();}catch(JSONException ex){return false;}
 }
}
