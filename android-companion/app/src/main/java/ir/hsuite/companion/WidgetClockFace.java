package ir.hsuite.companion;
import android.content.Context;
import android.graphics.Typeface;
import android.text.SpannableString;
import android.text.Spanned;
import android.text.style.ForegroundColorSpan;

/** Native digital clock faces. Never schedules minute-by-minute work in the app. */
final class WidgetClockFace {
 private WidgetClockFace(){}
 private static final int[][] FONTS={{R.font.hsuite_clock_standard_en,R.font.hsuite_clock_standard_fa,R.font.hsuite_clock_standard_ar},{R.font.hsuite_clock_bold_en,R.font.hsuite_clock_bold_fa,R.font.hsuite_clock_bold_ar},{R.font.hsuite_clock_thin_en,R.font.hsuite_clock_thin_fa,R.font.hsuite_clock_thin_ar},{R.font.hsuite_outline,R.font.hsuite_clock_outline_fa,R.font.hsuite_clock_outline_ar},{R.font.hsuite_clock_geometry_en,R.font.hsuite_clock_geometry_fa,R.font.hsuite_clock_geometry_ar},{R.font.hsuite_clock_ring_en,R.font.hsuite_clock_ring_fa,R.font.hsuite_clock_ring_ar}};
 private static final int[][] LAYOUTS={{R.layout.widget_clock_standard_en,R.layout.widget_clock_standard_fa,R.layout.widget_clock_standard_ar},{R.layout.widget_clock_bold_en,R.layout.widget_clock_bold_fa,R.layout.widget_clock_bold_ar},{R.layout.widget_clock_thin_en,R.layout.widget_clock_thin_fa,R.layout.widget_clock_thin_ar},{R.layout.widget_clock_outline_en,R.layout.widget_clock_outline_fa,R.layout.widget_clock_outline_ar},{R.layout.widget_clock_geometry_en,R.layout.widget_clock_geometry_fa,R.layout.widget_clock_geometry_ar},{R.layout.widget_clock_ring_en,R.layout.widget_clock_ring_fa,R.layout.widget_clock_ring_ar}};
 static Typeface typeface(Context c,int face,int script){return typefaceForGroup(c,WidgetStyle.clockGroup(face),script);}
 static Typeface typefaceForGroup(Context c,int group,int script){return c.getResources().getFont(FONTS[group][script]);}
 static int layout(int group,int script){return LAYOUTS[group][script];}
 static String sample(int face,int script,int hourMode){
   if(face==2)return "◷";
   return WidgetClockText.format(java.time.LocalTime.of(13,54),script,hourMode,WidgetStyle.prefersStacked(face));
 }
 static CharSequence tint(String text,int id,WidgetStyle.Colors colors){
   if(id!=7&&id!=16)return text;
   SpannableString span=new SpannableString(text);
   int split=Math.max(text.indexOf(':'),text.indexOf('\n'));
   if(split>0){span.setSpan(new ForegroundColorSpan(colors.accent),0,split,Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
      span.setSpan(new ForegroundColorSpan(colors.ink),split,text.length(),Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);}
   return span;
 }
 static float scale(int id){return id==6||id==12?.73f:1f;}
 static int decoration(int face,boolean ring,WidgetStyle.Colors c){
   boolean light=(c.ink&0x00ffffff)<0x00808080;
   if(ring)return ringDrawable(c);
   if(face==11)return light?R.drawable.widget_clock_capsule_light:R.drawable.widget_clock_capsule_dark;
   if(face==14)return light?R.drawable.widget_clock_frame_light:R.drawable.widget_clock_frame_dark;
   return 0;
 }
 static int ringDrawable(WidgetStyle.Colors c){return (c.ink&0x00ffffff)<0x00808080?R.drawable.widget_clock_ring_light:R.drawable.widget_clock_ring_dark;}
}
