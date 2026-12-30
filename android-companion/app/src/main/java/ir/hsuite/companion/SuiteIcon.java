package ir.hsuite.companion;

import android.graphics.*;
import android.graphics.drawable.Drawable;

/** Original simple native line icons. No third-party artwork or emoji-dependent shapes. */
final class SuiteIcon extends Drawable {
    private final String kind;private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
    SuiteIcon(String kind,int color){this.kind=kind;paint.setColor(color);paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(1.7f);paint.setStrokeCap(Paint.Cap.ROUND);paint.setStrokeJoin(Paint.Join.ROUND);}
    private void line(Canvas c,float x,float y,float a,float b){c.drawLine(x,y,a,b,paint);}
    private void rect(Canvas c,float x,float y,float a,float b){c.drawRoundRect(x,y,a,b,1.8f,1.8f,paint);}
    @Override public void draw(Canvas c){
        Rect b=getBounds();c.save();c.translate(b.left,b.top);c.scale(b.width()/24f,b.height()/24f);
        switch(kind){
            case "browser":
                c.drawCircle(12,12,10,paint);c.drawOval(7,2,17,22,paint);line(c,2,12,22,12);break;
            case "download":
                line(c,12,3,12,16);line(c,7,11,12,16);line(c,12,16,17,11);line(c,3,19,21,19);break;
            case "delete":
                line(c,3,6,21,6);line(c,8,6,8,3);line(c,8,3,16,3);line(c,16,3,16,6);rect(c,5,6,19,22);line(c,9,10,9,18);line(c,15,10,15,18);break;
            case "video":
                rect(c,2,4,16,20);line(c,16,10,22,6);line(c,22,6,22,18);line(c,22,18,16,14);break;
            case "more":
                c.drawCircle(5,12,1,paint);c.drawCircle(12,12,1,paint);c.drawCircle(19,12,1,paint);break;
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