package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class WidgetStyleTest {
 private static double channel(int v){double s=v/255.0;return s<=0.04045?s/12.92:Math.pow((s+0.055)/1.055,2.4);}
 private static double lum(int v){return .2126*channel(v>>16&255)+.7152*channel(v>>8&255)+.0722*channel(v&255);}
 private static double ratio(int a,int b){double x=lum(a),y=lum(b);return (Math.max(x,y)+.05)/(Math.min(x,y)+.05);}
 @Test public void paletteTextContrast(){for(int i=0;i<4;i++)for(boolean light:new boolean[]{true,false}){WidgetStyle.Colors c=new WidgetStyle(i,0,false).colors(light);for(int text:new int[]{c.ink,c.muted,c.accent})for(int bg:new int[]{c.top,c.bottom})assertTrue("palette "+i+", contrast "+ratio(text,bg),ratio(text,bg)>=4.5);}}
 @Test public void boundsAndCompactRules(){WidgetStyle s=new WidgetStyle(999,-1,false);assertEquals(0,s.palette);assertEquals(0,s.font);assertTrue(s.compactPrayer(150));assertFalse(s.compactPrayer(206));assertFalse(s.showSecondary(false,100));assertTrue(s.showSecondary(false,180));for(int i=0;i<4;i++){WidgetStyle dense=new WidgetStyle(i,i,true);assertTrue(dense.compactPrayer(500));assertFalse(dense.showSecondary(true,500));assertTrue(dense.fontSize(14)>=13);}}
 @Test public void originalAlertAndPersonalFileAreDistinct(){assertFalse(PrayerSound.playable(0,"content://old"));for(int i=1;i<=3;i++){assertTrue(PrayerSound.builtIn(i));assertTrue(PrayerSound.playable(i,""));assertFalse(PrayerSound.LABELS[i].contains("اذان"));}assertFalse(PrayerSound.playable(4,""));assertTrue(PrayerSound.playable(4,"content://local"));assertEquals(0,PrayerSound.valid(999));}
}
