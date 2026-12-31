package ir.hsuite.companion;
import android.content.*;

final class WidgetStylePrefs {
 private final SharedPreferences prefs;
 WidgetStylePrefs(Context c){prefs=c.getSharedPreferences("calendar_widget_style_v1",Context.MODE_PRIVATE);}
 WidgetStyle get(int id){try{int clock=prefs.getInt(id+"_clock",0);return new WidgetStyle(prefs.getInt(id+"_palette",0),prefs.getInt(id+"_font",1),prefs.getBoolean(id+"_dense",false),prefs.getInt(id+"_size",1),clock,prefs.getInt(id+"_digits",0),prefs.getInt(id+"_hourMode",clock==1?1:0),prefs.getInt(id+"_prayerStyle",0),prefs.getInt(id+"_opacity",0),prefs.getInt(id+"_prayerFrame",0));}catch(ClassCastException ignored){return new WidgetStyle(0,1,false);}}
 void save(int id,WidgetStyle value){prefs.edit().putInt(id+"_palette",value.palette).putInt(id+"_font",value.font).putBoolean(id+"_dense",value.dense).putInt(id+"_size",value.size).putInt(id+"_clock",value.clock).putInt(id+"_digits",value.digits).putInt(id+"_hourMode",value.hourMode).putInt(id+"_prayerStyle",value.prayerStyle).putInt(id+"_opacity",value.opacity).putInt(id+"_prayerFrame",value.prayerFrame).apply();}
 void remove(int id){prefs.edit().remove(id+"_palette").remove(id+"_font").remove(id+"_dense").remove(id+"_size").remove(id+"_clock").remove(id+"_digits").remove(id+"_hourMode").remove(id+"_prayerStyle").remove(id+"_opacity").remove(id+"_prayerFrame").apply();}
}
