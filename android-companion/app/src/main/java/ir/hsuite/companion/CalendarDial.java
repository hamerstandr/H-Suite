package ir.hsuite.companion;

import android.content.Context;
import android.graphics.*;
import android.view.View;
import java.time.ZonedDateTime;

/** Minute-hand clock drawn only while attached and visible, with no service. */
final class CalendarDial extends View {
 private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
 private final int face,ink,accent;
 private final Runnable tick=()->{invalidate();schedule();};
 CalendarDial(Context c,int face,int ink,int accent){
   super(c);this.face=face;this.ink=ink;this.accent=accent;
   setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO); // adjacent digital clock is accessible.
 }
 private void schedule(){
   removeCallbacks(tick);
   if(isAttachedToWindow()&&getWindowVisibility()==VISIBLE)
     postDelayed(tick,60_000L-System.currentTimeMillis()%60_000L+50);
 }
 @Override protected void onAttachedToWindow(){super.onAttachedToWindow();schedule();}
 @Override protected void onDetachedFromWindow(){removeCallbacks(tick);super.onDetachedFromWindow();}
 @Override protected void onWindowVisibilityChanged(int visibility){super.onWindowVisibilityChanged(visibility);if(visibility==VISIBLE)invalidate();schedule();}
 @Override protected void onDraw(Canvas canvas){
   super.onDraw(canvas);float x=getWidth()/2f,y=getHeight()/2f,r=Math.max(1,Math.min(x,y)-2);
   paint.setStyle(Paint.Style.FILL);paint.setColor(face);canvas.drawCircle(x,y,r,paint);
   paint.setStyle(Paint.Style.STROKE);paint.setColor(accent);paint.setStrokeWidth(Math.max(1,r*.035f));canvas.drawCircle(x,y,r*.94f,paint);
   paint.setStrokeCap(Paint.Cap.ROUND);paint.setColor(ink);
   for(int i=0;i<12;i++){double a=Math.PI*i/6;float inner=r*(i%3==0?.76f:.84f),outer=r*.89f;
     paint.setStrokeWidth(r*(i%3==0?.035f:.018f));canvas.drawLine(x+(float)Math.sin(a)*inner,y-(float)Math.cos(a)*inner,x+(float)Math.sin(a)*outer,y-(float)Math.cos(a)*outer,paint);}
   ZonedDateTime now=ZonedDateTime.now(LocalCalendar.IRAN);
   hand(canvas,x,y,r*.46f,Math.PI*(now.getHour()%12+now.getMinute()/60.0)/6,ink,r*.065f);
   hand(canvas,x,y,r*.68f,Math.PI*now.getMinute()/30,accent,r*.045f);
   paint.setStyle(Paint.Style.FILL);paint.setColor(accent);canvas.drawCircle(x,y,r*.075f,paint);
 }
 private void hand(Canvas c,float x,float y,float len,double angle,int color,float width){
   paint.setColor(color);paint.setStrokeWidth(width);paint.setStrokeCap(Paint.Cap.ROUND);
   c.drawLine(x,y,x+(float)Math.sin(angle)*len,y-(float)Math.cos(angle)*len,paint);
 }
}
