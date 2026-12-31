package ir.hsuite.companion;
import android.content.*;

final class WidgetStylePrefs {
 private final SharedPreferences prefs;
 WidgetStylePrefs(Context c){prefs=c.getSharedPreferences("calendar_widget_style_v1",Context.MODE_PRIVATE);}
 WidgetStyle get(int id){try{return new WidgetStyle(prefs.getInt(id+"_palette",0),prefs.getInt(id+"_font",0),prefs.getBoolean(id+"_dense",false));}catch(ClassCastException ignored){return new WidgetStyle(0,0,false);}}
 void save(int id,WidgetStyle value){prefs.edit().putInt(id+"_palette",value.palette).putInt(id+"_font",value.font).putBoolean(id+"_dense",value.dense).apply();}
 void remove(int id){prefs.edit().remove(id+"_palette").remove(id+"_font").remove(id+"_dense").apply();}
}
