package ir.hsuite.companion;

import android.graphics.*;
import android.graphics.drawable.Drawable;

/** Original simple native line icons. No third-party artwork or emoji-dependent shapes. */
final class SuiteIcon extends Drawable {
    private final String kind;private final int intrinsic;private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
    SuiteIcon(String kind,int color){this(kind,color,24);}
    SuiteIcon(String kind,int color,int intrinsic){this.kind=kind;this.intrinsic=intrinsic;paint.setColor(color);paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(1.7f);paint.setStrokeCap(Paint.Cap.ROUND);paint.setStrokeJoin(Paint.Join.ROUND);}
    @Override public int getIntrinsicWidth(){return intrinsic;}
    @Override public int getIntrinsicHeight(){return intrinsic;}
    private void line(Canvas c,float x,float y,float a,float b){c.drawLine(x,y,a,b,paint);}
    private void rect(Canvas c,float x,float y,float a,float b){c.drawRoundRect(x,y,a,b,1.8f,1.8f,paint);}
    @Override public void draw(Canvas c){
        Rect b=getBounds();c.save();c.translate(b.left,b.top);c.scale(b.width()/24f,b.height()/24f);
        switch(kind){
            case "calendar":
                rect(c,3,5,21,22);line(c,3,10,21,10);line(c,7,3,7,7);line(c,17,3,17,7);for(int y:new int[]{14,18})for(int x:new int[]{7,12,17})c.drawCircle(x,y,.6f,paint);break;
            case "browser":
                c.drawCircle(12,12,10,paint);c.drawOval(7,2,17,22,paint);line(c,2,12,22,12);break;
            case "download":
                line(c,12,3,12,16);line(c,7,11,12,16);line(c,12,16,17,11);line(c,3,19,21,19);break;
            case "delete":
                line(c,3,6,21,6);line(c,8,6,8,3);line(c,8,3,16,3);line(c,16,3,16,6);rect(c,5,6,19,22);line(c,9,10,9,18);line(c,15,10,15,18);break;
            case "video":
                rect(c,2,4,16,20);line(c,16,10,22,6);line(c,22,6,22,18);line(c,22,18,16,14);break;
            case "browser-more":
                c.drawCircle(12,5,1,paint);c.drawCircle(12,12,1,paint);c.drawCircle(12,19,1,paint);break;
            case "more":
                c.drawCircle(5,12,1,paint);c.drawCircle(12,12,1,paint);c.drawCircle(19,12,1,paint);break;
            case "arrow-right":
                line(c,3,12,21,12);line(c,21,12,14,5);line(c,21,12,14,19);break;
            case "arrow-left":
                line(c,21,12,3,12);line(c,3,12,10,5);line(c,3,12,10,19);break;
            case "arrow-up":
                line(c,12,21,12,3);line(c,12,3,5,10);line(c,12,3,19,10);break;
            case "arrow-down":
                line(c,12,3,12,21);line(c,12,21,5,14);line(c,12,21,19,14);break;
            case "home":
                line(c,2,10,12,2);line(c,12,2,22,10);line(c,5,8,5,21);line(c,5,21,19,21);line(c,19,21,19,8);
                line(c,10,21,10,14);line(c,10,14,14,14);line(c,14,14,14,21);break;
            case "tabs": case "tabs1": case "tabs2": case "tabs3":
                rect(c,3,3,21,21);
                if(kind.length()==5){paint.setStyle(Paint.Style.FILL);paint.setTextSize(13);paint.setTypeface(Typeface.create("sans-serif",Typeface.BOLD));paint.setTextAlign(Paint.Align.CENTER);c.drawText(kind.substring(4),12f,16.5f,paint);paint.setStyle(Paint.Style.STROKE);}break;
            case "tab-active":
                rect(c,3,5,21,21);line(c,3,9,21,9);line(c,7,15,10,18);line(c,10,18,17,12);break;
            case "bookmark":
                Path mark=new Path();mark.moveTo(6,3);mark.lineTo(18,3);mark.lineTo(18,22);mark.lineTo(12,17);mark.lineTo(6,22);mark.close();c.drawPath(mark,paint);break;
            case "history":
                c.drawArc(3,3,21,21,215,305,false,paint);line(c,3,4,3,11);line(c,3,11,10,11);line(c,12,7,12,12);line(c,12,12,16,14);break;
            case "list":
                for(int y:new int[]{5,12,19}){c.drawCircle(4,y,0.9f,paint);line(c,8,y,21,y);}break;
            case "tools":
                line(c,3,6,8,6);line(c,12,6,21,6);c.drawCircle(10,6,2,paint);
                line(c,3,12,14,12);line(c,18,12,21,12);c.drawCircle(16,12,2,paint);
                line(c,3,18,6,18);line(c,10,18,21,18);c.drawCircle(8,18,2,paint);break;
            case "copy":
                rect(c,6,6,21,21);line(c,3,16,3,3);line(c,3,3,16,3);break;
            case "phone":
                rect(c,6,2,18,22);line(c,10,5,14,5);line(c,10,19,14,19);break;
            case "add":
                line(c,12,5,12,19);line(c,5,12,19,12);break;

            case "qr":
                rect(c,2,2,9,9);rect(c,15,2,22,9);rect(c,2,15,9,22);
                line(c,16,15,20,15);line(c,20,15,20,19);line(c,15,19,15,22);line(c,19,22,22,22);break;
            case "wifi":
                c.drawArc(2,2,22,22,225,90,false,paint);c.drawArc(6,7,18,19,225,90,false,paint);c.drawArc(10,12,14,16,225,90,false,paint);c.drawCircle(12,19,1,paint);break;
            case "desktop":
                rect(c,2,3,22,16);line(c,12,16,12,21);line(c,7,21,17,21);break;
            case "send":
                line(c,3,12,20,12);line(c,20,12,14,6);line(c,20,12,14,18);break;
            case "receive":
                line(c,21,12,4,12);line(c,4,12,10,6);line(c,4,12,10,18);break;
            case "music":
                line(c,10,5,20,3);line(c,20,3,20,16);line(c,10,5,10,18);c.drawOval(3,16,10,21,paint);c.drawOval(13,14,20,19,paint);break;
            case "play":
                Path play=new Path();play.moveTo(7,3);play.lineTo(21,12);play.lineTo(7,21);play.close();c.drawPath(play,paint);break;
            case "pause":
                rect(c,6,4,10,20);rect(c,14,4,18,20);break;
            case "stop":
                rect(c,5,5,19,19);break;
            case "previous":
                line(c,4,5,4,19);line(c,19,5,7,12);line(c,7,12,19,19);line(c,19,19,19,5);break;
            case "next":
                line(c,20,5,20,19);line(c,5,5,17,12);line(c,17,12,5,19);line(c,5,19,5,5);break;
            case "gallery":
                rect(c,2,3,22,21);c.drawCircle(16,8,2,paint);line(c,3,17,10,10);line(c,10,10,20,19);break;
            case "clipboard":
                rect(c,4,5,20,22);rect(c,8,2,16,7);line(c,8,12,16,12);line(c,8,17,16,17);break;
            case "file":
                line(c,5,2,15,2);line(c,15,2,21,8);line(c,21,8,21,22);line(c,21,22,5,22);line(c,5,22,5,2);line(c,15,2,15,8);line(c,15,8,21,8);line(c,8,13,17,13);break;
            case "clear":
                line(c,6,6,18,18);line(c,18,6,6,18);break;
            case "search":
                c.drawCircle(10,10,6,paint);line(c,15,15,21,21);break;
            case "lock":
                rect(c,4,10,20,22);c.drawArc(7,2,17,16,180,180,false,paint);line(c,12,15,12,18);break;
            case "disconnect":
                line(c,5,4,5,20);line(c,5,4,12,4);line(c,5,20,12,20);line(c,10,12,22,12);line(c,22,12,17,7);line(c,22,12,17,17);break;
            case "refresh":
                c.drawArc(4,4,20,20,30,285,false,paint);line(c,20,8,20,3);line(c,20,8,15,8);break;
            default:
                c.drawCircle(12,12,9,paint);line(c,8,12,11,15);line(c,11,15,17,8);
        }
        c.restore();
    }
    @Override public void setAlpha(int alpha){paint.setAlpha(alpha);invalidateSelf();}
    @Override public void setColorFilter(ColorFilter filter){paint.setColorFilter(filter);invalidateSelf();}
    @Override public int getOpacity(){return PixelFormat.TRANSLUCENT;}
}