package ir.hsuite.companion;

import android.content.Context;
import android.graphics.*;
import android.text.*;
import android.text.style.RelativeSizeSpan;
import android.util.TypedValue;
import android.widget.RemoteViews;
import java.time.*;

/** Rasterize only the clock with app fonts. Launcher typeface overrides cannot change the glyphs.
 * Uses a bounded bitmap, no wallpaper, no network, no continuously running service. */
final class WidgetClockRenderer {
 private WidgetClockRenderer(){}
 static CharSequence label(String text,int face,WidgetStyle.Colors colors,boolean twelve){
   SpannableString span=new SpannableString(WidgetClockFace.tint(text,face,colors));
   if(twelve){int mark=text.lastIndexOf(' ');if(mark!=-1)span.setSpan(new RelativeSizeSpan(.55f),mark+1,text.length(),Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);}
   return span;
 }
 static RemoteViews render(Context c,WidgetStyle s,WidgetStyle.Colors colors,boolean full,boolean compact,int height,int width,String zone,boolean analog){
   int script=s.numeralScript(java.util.Locale.getDefault().getLanguage());
   int face=analog?0:s.clock,group=analog?0:s.displayClockGroup(full,compact,height,width);
   boolean ring=!analog&&s.ringClock(full,compact,height,width),stacked=!analog&&s.stackedClock(full,compact,height,width);
   int size=analog?s.analogTimeSize(full,compact,width):s.clockSize(full,compact,height,width);
   String text=WidgetClockText.format(LocalTime.now(ZoneId.of(zone)),script,s.hourMode,stacked);
   float density=c.getResources().getDisplayMetrics().density;
   int dpWidth=ring?120:Math.max(70,(compact?width/2:width)-16);
   int pxWidth=Math.max(70,Math.min(896,Math.round(dpWidth*density)));
   int padding=Math.max(2,Math.round(4*density));
   TextPaint paint=new TextPaint(Paint.ANTI_ALIAS_FLAG);paint.setTypeface(WidgetClockFace.typefaceForGroup(c,group,script));paint.setTextSize(TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_SP,size,c.getResources().getDisplayMetrics()));paint.setTextScaleX(WidgetClockFace.scale(face));paint.setColor(s.vividClock()&&!analog?colors.accent:colors.ink);
   CharSequence styled=label(text,face,colors,s.hourMode==1);
   StaticLayout layout=layout(styled,paint,pxWidth-2*padding);
   int maxLines=stacked?2:1;
   while((layout.getLineCount()>maxLines||layout.getHeight()>Math.max(36,Math.min(480,Math.round((ring?112:Math.max(40,height-70))*density))))&&paint.getTextSize()>12){paint.setTextSize(paint.getTextSize()*.9f);layout=layout(styled,paint,pxWidth-2*padding);}
   int pxHeight=ring?pxWidth:Math.max(1,Math.min(480,layout.getHeight()+padding*2));
   Bitmap bitmap=Bitmap.createBitmap(pxWidth,pxHeight,Bitmap.Config.ARGB_8888);bitmap.setDensity(c.getResources().getDisplayMetrics().densityDpi);
   Canvas canvas=new Canvas(bitmap);int decoration=WidgetClockFace.decoration(face,ring,colors);
   if(decoration!=0){android.graphics.drawable.Drawable drawable=c.getDrawable(decoration);if(drawable!=null){drawable.setBounds(0,0,pxWidth,pxHeight);drawable.draw(canvas);}}
   canvas.save();canvas.translate(padding,Math.max(0,(pxHeight-layout.getHeight())/2f));layout.draw(canvas);canvas.restore();
   RemoteViews rv=new RemoteViews(c.getPackageName(),R.layout.widget_clock_raster);
   rv.setImageViewBitmap(R.id.widget_clock_rendered,bitmap);
   rv.setContentDescription(R.id.widget_clock_rendered,text.replace('\n',' '));
   if(android.os.Build.VERSION.SDK_INT>=31){if(ring)rv.setViewLayoutWidth(R.id.widget_clock_rendered,120,TypedValue.COMPLEX_UNIT_DIP);rv.setViewLayoutHeight(R.id.widget_clock_rendered,pxHeight/density,TypedValue.COMPLEX_UNIT_DIP);}
   return rv;
 }
 private static StaticLayout layout(CharSequence text,TextPaint paint,int width){return StaticLayout.Builder.obtain(text,0,text.length(),paint,Math.max(1,width)).setAlignment(Layout.Alignment.ALIGN_CENTER).setTextDirection(TextDirectionHeuristics.LTR).setIncludePad(false).setLineSpacing(0,.93f).build();}
}
