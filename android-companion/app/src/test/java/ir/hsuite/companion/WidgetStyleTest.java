package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class WidgetStyleTest {
 private static double channel(int v){double s=v/255.0;return s<=0.04045?s/12.92:Math.pow((s+0.055)/1.055,2.4);}
 private static double lum(int v){return .2126*channel(v>>16&255)+.7152*channel(v>>8&255)+.0722*channel(v&255);}
 private static double ratio(int a,int b){double x=lum(a),y=lum(b);return (Math.max(x,y)+.05)/(Math.min(x,y)+.05);}
 @Test public void paletteTextContrast(){for(int i=0;i<WidgetStyle.PALETTES.length;i++)for(boolean light:new boolean[]{true,false}){WidgetStyle.Colors c=new WidgetStyle(i,0,false).colors(light);for(int text:new int[]{c.ink,c.muted,c.accent})for(int bg:new int[]{c.top,c.bottom})assertTrue("palette "+i+", contrast "+ratio(text,bg),ratio(text,bg)>=4.5);}}
 @Test public void boundsAndCompactRules(){WidgetStyle s=new WidgetStyle(999,-1,false);assertEquals(0,s.palette);assertEquals(0,s.font);assertTrue(s.compactPrayer(150));assertFalse(s.compactPrayer(206));assertFalse(s.showSecondary(false,100));assertTrue(s.showSecondary(false,180));for(int i=0;i<4;i++){WidgetStyle dense=new WidgetStyle(i,i,true);assertTrue(dense.compactPrayer(500));assertFalse(dense.showSecondary(true,500));assertTrue(dense.fontSize(14)>=13);}}
 @Test public void contentSizeAndClockAreIndependentAndBounded(){
   WidgetStyle old=new WidgetStyle(1,2,false);assertEquals(1,old.size);assertEquals(0,old.clock);
   WidgetStyle large=new WidgetStyle(3,1,false,2,2);assertTrue(large.fontSize(30)>old.fontSize(30));
   assertEquals(0,large.fit(false,100,140).size);assertEquals(2,large.fit(true,260,370).size);
   assertEquals(1,large.fit(true,205,300).size);assertFalse(large.analog(30));assertTrue(large.analog(31));
   assertTrue(large.fit(true,140,290).analogDp(true,true,140)<=40);
   assertEquals("h:mm a",new WidgetStyle(0,0,false,1,1).clockFormat());
   WidgetStyle invalid=new WidgetStyle(0,0,false,-1,999);assertEquals(1,invalid.size);assertEquals(0,invalid.clock);
 }
 @Test public void creativeClockFacesRetainIdsAndAdaptToHost(){
  assertArrayEquals(new int[]{0,1,3,4,5,6,7,8,9,10,11,12,13,14,15,16},WidgetStyle.availableClockIds(30));assertArrayEquals(new int[]{0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16},WidgetStyle.availableClockIds(31));
  WidgetStyle stacked=new WidgetStyle(4,1,false,2,3),large=new WidgetStyle(5,1,false,2,4);
  assertEquals("HH\nmm",stacked.clockFormat(false,false,220,190));assertEquals("HH:mm",stacked.clockFormat(false,false,110,140));
  assertEquals("HH:mm",stacked.clockFormat(true,true,160,300));assertEquals("HH\nmm",stacked.clockFormat(true,false,310,330));
  assertTrue(large.clockSize(false,false,220,190)>large.clockSize(false,false,110,140));assertTrue(stacked.clockSize(false,false,220,190)<=large.clockSize(false,false,220,190));
  assertFalse(new WidgetStyle(4,1,true,2,3).stackedClock(false,false,300,300));assertEquals(3,stacked.fit(false,100,140).clock);assertEquals(4,large.fit(false,100,140).clock);
 }
 @Test public void readableLockScreenClockKeepsPriorIdsAndFitsSmallWidgets(){
  for(int size=0;size<3;size++)for(int font=0;font<4;font++){
   WidgetStyle s=new WidgetStyle(0,font,false,size,5);
   WidgetStyle small=s.fit(false,100,140),large=s.fit(false,280,340);
   assertTrue(s.lockClock());assertEquals(5,small.clock);assertEquals("HH:mm",s.clockFormat(false,false,280,340));
   assertTrue(small.clockSize(false,false,100,140)>=28);assertTrue(small.clockSize(false,false,100,140)<=40);
   assertTrue(large.clockSize(false,false,280,340)>small.clockSize(false,false,100,140));
   assertTrue(s.clockSize(true,true,138,290)<=35);
   assertTrue(small.dateSize(false,false,false)>=14);assertTrue(small.detailSize(false,false,false)>=13);
   assertEquals(12,s.cellSize(290));assertTrue(s.cellSize(380)>=13);
  }
 }
 @Test public void referenceInspiredFacesKeepStableIdsAndFitHosts(){
  assertEquals(17,WidgetStyle.CLOCKS.length);
  for(int id=6;id<=10;id++)for(int size=0;size<3;size++)for(int font=0;font<4;font++){
   WidgetStyle s=new WidgetStyle(1,font,false,size,id);
   assertTrue(s.customClock());assertEquals(id,s.fit(false,100,140).clock);
   assertEquals("HH:mm",s.clockFormat(true,true,146,290));assertTrue(s.clockSize(true,true,146,290)<=35);
   assertTrue(s.clockSize(false,false,110,140)>=22);
   assertTrue(s.dateSize(true,true,false)>=14);assertTrue(s.detailSize(true,true,false)>=13);
   if(id==7||id==8){assertEquals("HH\nmm",s.clockFormat(true,false,370,390));assertEquals("HH:mm",s.clockFormat(true,false,240,390));}
   if(id==10){assertTrue(s.ringClock(true,false,370,390));assertFalse(s.ringClock(true,true,140,290));assertFalse(s.ringClock(true,false,300,390));}
  }
 }
 @Test public void numeralAndClockStyleAreIndependentFromBodyFontAndSurviveFit(){
  for(int face=0;face<=10;face++)for(int digits=0;digits<4;digits++){
   WidgetStyle first=new WidgetStyle(0,0,false,2,face,digits);
   WidgetStyle last=new WidgetStyle(0,3,false,2,face,digits);
   assertEquals(digits,first.fit(true,160,290).digits);
   assertEquals(face,first.fit(true,160,290).clock);
   assertEquals(first.clockSize(true,false,370,390),last.clockSize(true,false,370,390));
   assertEquals(digits==1?1:digits==2?2:digits==3?0:1,first.numeralScript("fa"));
   assertEquals(digits==1?1:digits==2?2:digits==3?0:2,first.numeralScript("ar"));
   assertEquals(digits==1?1:digits==2?2:0,first.numeralScript("en"));
  }
  assertEquals(0,new WidgetStyle(0,0,false,1,5,999).digits);
  assertEquals(5,new WidgetStyle(0,0,false,2,10).displayClockGroup(true,false,370,390));
  assertEquals(4,new WidgetStyle(0,0,false,2,10).displayClockGroup(true,true,140,290));
 }
 @Test public void clockModeIsIndependentAndLegacyTwelveHourMigrates(){
  assertEquals(1,new WidgetStyle(0,1,false,2,1).hourMode);
  assertEquals(0,new WidgetStyle(0,1,false,2,5).hourMode);
  assertEquals(16,WidgetStyle.pickerClockIds(31).length);
  assertFalse(java.util.Arrays.stream(WidgetStyle.pickerClockIds(31)).anyMatch(i->i==1));
  for(int face:WidgetStyle.pickerClockIds(31))for(int mode=0;mode<2;mode++)for(int digits=0;digits<4;digits++){
   WidgetStyle st=new WidgetStyle(0,1,false,2,face,digits,mode);
   WidgetStyle fitted=st.fit(true,140,290);
   assertEquals(mode,fitted.hourMode);assertEquals(face,fitted.clock);assertEquals(digits,fitted.digits);
   assertEquals(mode==1?"h:mm a":"HH:mm",st.clockFormat(true,true,140,290));
   assertEquals(mode==1?"h:mm a":"HH:mm",st.clockFormat());
   if(WidgetStyle.prefersStacked(face))assertEquals(mode==1?"h\nmm a":"HH\nmm",st.clockFormat(true,false,380,390));
   assertTrue(st.clockSize(true,true,140,290)>=14);
   assertTrue(st.clockSize(true,true,140,290)<=35);
  }
 }
 @Test public void originalAlertAndPersonalFileAreDistinct(){assertFalse(PrayerSound.playable(0,"content://old"));for(int i=1;i<=3;i++){assertTrue(PrayerSound.builtIn(i));assertTrue(PrayerSound.playable(i,""));assertFalse(PrayerSound.LABELS[i].contains("اذان"));}assertFalse(PrayerSound.playable(4,""));assertTrue(PrayerSound.playable(4,"content://local"));assertEquals(0,PrayerSound.valid(999));}
 @Test public void prayerAppearanceAndOpacityAreIndependentAndSurviveFit(){
   for(int prayer=0;prayer<3;prayer++)for(int opacity=0;opacity<4;opacity++){
     WidgetStyle s=new WidgetStyle(4,2,false,2,7,2,1,prayer,opacity);
     WidgetStyle fitted=s.fit(true,150,290);
     assertEquals(prayer,fitted.prayerStyle);assertEquals(opacity,fitted.opacity);
     assertEquals(prayer!=2,s.showPrayerGrid());
     assertEquals(prayer==1?"12:15|name":"name|12:15",s.prayerText("name","12:15","|"));
     assertEquals(new int[]{255,217,179,140}[opacity],s.backgroundColor(0xff123456)>>>24);
     assertEquals(0x123456,s.backgroundColor(0xff123456)&0xffffff);
   }
   assertEquals(0,new WidgetStyle(0,1,false,1,0,0,0,99,-1).opacity);
 }
 @Test public void independentClockUsesExplicitDigitsAndDayPeriod(){
   assertEquals("12:03 am",WidgetClockText.format(java.time.LocalTime.of(0,3),0,1,false));
   assertEquals("12:03 pm",WidgetClockText.format(java.time.LocalTime.of(12,3),0,1,false));
   assertEquals("۹:۰۵ ب.ظ",WidgetClockText.format(java.time.LocalTime.of(21,5),1,1,false));
   assertEquals("١٢\n٠٣ ص",WidgetClockText.format(java.time.LocalTime.of(0,3),2,1,true));
   assertEquals("٩:٠٥ م",WidgetClockText.format(java.time.LocalTime.of(21,5),2,1,false));
   assertEquals("۰۱:۰۲",WidgetClockText.format(java.time.LocalTime.of(1,2),1,0,false));
   assertEquals("23:59",WidgetClockText.format(java.time.LocalTime.of(23,59),0,0,false));
   assertEquals("٠٠:٠٠",WidgetClockText.format(java.time.LocalTime.MIDNIGHT,2,0,false));
   assertEquals(120100L,WidgetClockText.nextMinute(119999L));
   assertFalse(WidgetClockText.needsIndependentClock(new WidgetStyle(0,1,false,1,4,0,0)));
   assertTrue(WidgetClockText.needsIndependentClock(new WidgetStyle(0,1,false,1,4,3,0)));
   assertTrue(WidgetClockText.needsIndependentClock(new WidgetStyle(0,1,false,1,4,0,1)));
 }
 @Test public void prayerFramesAreIndependentAndRetainedOnFit(){
  for(int frame=0;frame<3;frame++)for(int order=0;order<3;order++){
    WidgetStyle s=new WidgetStyle(2,1,false,2,4,3,1,order,1,frame),fit=s.fit(true,145,290);
    assertEquals(frame,fit.prayerFrame);assertEquals(order,fit.prayerStyle);assertEquals(3,fit.digits);
    assertEquals(frame==1&&order!=2,fit.groupPrayerFrame());assertEquals(frame==2&&order!=2,fit.cellPrayerFrame());
  }
  assertEquals(0,new WidgetStyle(0,1,false,1,0,0,0,0,0,99).prayerFrame);
 }
 @Test public void minuteStatusAndNextSummaryHaveNoRedundancy(){
  java.time.Instant at=java.time.Instant.parse("2026-12-31T21:48:00Z");
  java.time.Instant next=at.plusSeconds(3*3600+53*60);
  assertEquals("تا وقت بعد: ۳ ساعت و ۵۳ دقیقه",WidgetMinuteLabel.remaining(at,next));
  assertEquals("تا وقت بعد: ۳ ساعت و ۵۲ دقیقه",WidgetMinuteLabel.remaining(at.plusSeconds(60),next));
  assertEquals("تا وقت بعد: ۱ دقیقه",WidgetMinuteLabel.remaining(next.minusSeconds(1),next));
  assertEquals("تا وقت بعد: ۰ دقیقه",WidgetMinuteLabel.remaining(next,next));
  assertEquals("تا وقت بعد: ۱ ساعت",WidgetMinuteLabel.remaining(at,at.plusSeconds(3600)));
  assertEquals("تا وقت بعد: نامشخص",WidgetMinuteLabel.remaining(at,null));
  for(int order=0;order<3;order++){
   WidgetStyle s=new WidgetStyle(0,1,false,1,4,0,0,order,0);
   assertEquals(order==2,s.showNextPrayerSummary(true));
   assertTrue(s.showNextPrayerSummary(false));
  }
 }
}
