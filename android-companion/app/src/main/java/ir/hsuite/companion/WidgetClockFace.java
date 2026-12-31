package ir.hsuite.companion;
import android.content.Context;
import android.graphics.Typeface;
import android.text.SpannableString;
import android.text.Spanned;
import android.text.style.ForegroundColorSpan;

/** Native digital clock faces. Never schedules minute-by-minute work in the app. */
final class WidgetClockFace {
 private WidgetClockFace(){}
 static Typeface typeface(Context c,int id,Typeface normal){
   return switch(id){
     case 5->Typeface.create("sans-serif-condensed",Typeface.BOLD);
     case 6->Typeface.create("sans-serif-thin",Typeface.NORMAL);
     case 7->Typeface.create("sans-serif-condensed",Typeface.BOLD);
     case 8->c.getResources().getFont(R.font.hsuite_outline);
     case 9->Typeface.create("monospace",Typeface.BOLD);
     case 10->Typeface.create("sans-serif-medium",Typeface.NORMAL);
     default->Typeface.create(normal,Typeface.BOLD);
   };
 }
 static CharSequence tint(String text,int id,WidgetStyle.Colors colors){
   if(id!=7)return text;
   SpannableString span=new SpannableString(text);
   int split=Math.max(text.indexOf(':'),text.indexOf('\n'));
   if(split>0){span.setSpan(new ForegroundColorSpan(colors.accent),0,split,Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
      span.setSpan(new ForegroundColorSpan(colors.ink),split,text.length(),Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);}
   return span;
 }
 static float scale(int id){return id==6?.73f:1f;}
 static int ringDrawable(WidgetStyle.Colors c){return (c.ink&0x00ffffff)<0x00808080?R.drawable.widget_clock_ring_light:R.drawable.widget_clock_ring_dark;}
}
