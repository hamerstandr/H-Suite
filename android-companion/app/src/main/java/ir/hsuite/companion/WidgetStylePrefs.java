package ir.hsuite.companion;
import android.content.*;

final class WidgetStylePrefs {
 private final SharedPreferences prefs;
 WidgetStylePrefs(Context c){prefs=c.getSharedPreferences("calendar_widget_style_v1",Context.MODE_PRIVATE);}
 WidgetStyle get(int id){try{return new WidgetStyle(prefs.getInt(id+"_palette",0),prefs.getInt(id+"_font",1),prefs.getBoolean(id+"_dense",false),prefs.getInt(id+"_size",1),prefs.getInt(id+"_clock",0),prefs.getInt(id+"_digits",0));}catch(ClassCastException ignored){return new WidgetStyle(0,1,false);}}
 void save(int id,WidgetStyle value){prefs.edit().putInt(id+"_palette",value.palette).putInt(id+"_font",value.font).putBoolean(id+"_dense",value.dense).putInt(id+"_size",value.size).putInt(id+"_clock",value.clock).putInt(id+"_digits",value.digits).apply();}
 void remove(int id){prefs.edit().remove(id+"_palette").remove(id+"_font").remove(id+"_dense").remove(id+"_size").remove(id+"_clock").remove(id+"_digits").apply();}
}
