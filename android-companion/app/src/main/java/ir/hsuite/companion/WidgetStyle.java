package ir.hsuite.companion;

/** Per-widget style IDs; validate preference inputs and keep responsive rules deterministic. */
final class WidgetStyle {
 static final String[] PALETTES={"هماهنگ با برنامه","آبی نیمه‌شب","بنفش یاسی","کهربایی","آسمان صبحگاهی","رز شب"};
 static final String[] FONTS={"فونت گوشی","وزیرمتن","استعداد","نسخ عربی"};
 static final String[] SIZES={"کوچک","معمولی","بزرگ"};
 static final String[] CLOCKS={"دیجیتال ۲۴ ساعته","دیجیتال ۱۲ ساعته","عقربه‌ای","دوطبقهٔ نوری","ساعت بزرگ مینیمال","ساعت قفل‌صفحه‌ای","کشیدهٔ مینیمال","دو رنگِ عمودی","خطی دیجیتال","ساعت هندسی","حلقهٔ نور"};
 static final String[] NUMERALS={"هماهنگ با زبان گوشی","فارسی (۰۱۲۳۴)","عربی (٠١٢٣٤)","انگلیسی (01234)"};
 final int palette,font,size,clock,digits;final boolean dense;
 WidgetStyle(int palette,int font,boolean dense){this(palette,font,dense,1,0);}
 WidgetStyle(int palette,int font,boolean dense,int size,int clock){this(palette,font,dense,size,clock,0);}
 WidgetStyle(int palette,int font,boolean dense,int size,int clock,int digits){this.digits=range(digits,NUMERALS.length);this.palette=range(palette,PALETTES.length);this.font=range(font,FONTS.length);this.dense=dense;this.size=size>=0&&size<SIZES.length?size:1;this.clock=range(clock,CLOCKS.length);}
 private static int range(int value,int count){return value>=0&&value<count?value:0;}
 static final class Colors {final int top,bottom,ink,muted,accent,stroke;Colors(int t,int b,int i,int m,int a,int s){top=t;bottom=b;ink=i;muted=m;accent=a;stroke=s;}}
 Colors colors(boolean light){return switch(palette){
  case 1->new Colors(0xff254b79,0xff10223e,0xfff5faff,0xffd4e7ff,0xffa6dcff,0xff527bbb);
  case 2->new Colors(0xff50336e,0xff251b40,0xfffff8ff,0xffe8d4ff,0xffefd1ff,0xff9269be);
  case 3->new Colors(0xff5b421e,0xff302410,0xfffff9ed,0xfff6e0b6,0xffffd989,0xffaa8850);
  case 4->new Colors(0xffedf7ff,0xffbcdcf2,0xff132e4c,0xff36516a,0xff075a70,0xff719bb9);
  case 5->new Colors(0xff5b3047,0xff261c39,0xfffff4fb,0xffefd0e0,0xffffb4d2,0xffae708f);
  default->light?new Colors(0xffeafbf4,0xffbce7d7,0xff173d35,0xff385c54,0xff006b49,0xff478b76):new Colors(0xff265346,0xff0b2a25,0xfff4fff9,0xffc7e8db,0xff91f5b9,0xff689b80);
 };}
 boolean compactPrayer(int height){return dense||height>0&&height<185;}
 boolean showSecondary(boolean occasion,int height){return !dense&&(height<=0||height>=(occasion?105:145));}
 int fontSize(int base){int adjusted=Math.round(base*(size==0?.90f:size==2?1.13f:1f));return Math.max(10,adjusted-(font==3?1:0));}
 WidgetStyle fit(boolean full,int height,int width){int allowed=height>0&&height<(full?175:110)||width>0&&width<(full?290:150)?0:height>0&&height<(full?235:160)||width>0&&width<(full?320:190)?1:2;return new WidgetStyle(palette,font,dense,Math.min(size,allowed),clock,digits);}
 int numeralScript(String language){return switch(digits){case 1->1;case 2->2;case 3->0;default->"fa".equals(language)?1:"ar".equals(language)?2:0;};}
 static int clockGroup(int face){return switch(face){case 3,4,5,7->1;case 6->2;case 8->3;case 9->4;case 10->5;default->0;};}
 int displayClockGroup(boolean full,boolean compact,int height,int width){return clock==10&&!ringClock(full,compact,height,width)?4:clockGroup(clock);}
 int clockFontSize(int base){return Math.max(10,Math.round(base*(size==0?.90f:size==2?1.13f:1f)));}
 boolean analog(int api){return clock==2&&api>=31;}
 // New formats retain persisted IDs: analog remains 2, creative faces use 3 and 4.
 static int[] availableClockIds(int api){return api>=31?new int[]{0,1,2,3,4,5,6,7,8,9,10}:new int[]{0,1,3,4,5,6,7,8,9,10};}
 boolean stackedClock(boolean full,boolean compact,int height,int width){return (clock==3||clock==7||clock==8)&&!compact&&!dense&&height>=(full?(clock==3?290:330):(clock==3?190:230))&&width>=(full?300:150);}
 String clockFormat(){return clock==1?"h:mm a":"HH:mm";}
 String clockFormat(boolean full,boolean compact,int height,int width){return stackedClock(full,compact,height,width)?"HH\nmm":clockFormat();}
 int clockSize(boolean full,boolean compact,int height,int width){
   if(clock>=6)return enhancedClockSize(full,compact,height,width);
   if(lockClock())return lockClockSize(full,compact,height,width);
   if(stackedClock(full,compact,height,width))return clockFontSize(full?31:29);
   if(clock==4&&!compact&&!dense&&height>=(full?250:164)&&width>=(full?300:160))return clockFontSize(full?43:36);
   return clockFontSize(full?(clock==1?(compact?21:30):(compact?26:38)):(clock==1?22:30));
 }
 boolean lockClock(){return clock==5;}
 boolean customClock(){return clock>=6;}
 boolean ringClock(boolean full,boolean compact,int height,int width){return clock==10&&!compact&&!dense&&height>=(full?350:235)&&width>=(full?290:150);}
 int enhancedClockSize(boolean full,boolean compact,int height,int width){
   if(ringClock(full,compact,height,width))return Math.min(28,clockFontSize(26));
   if(stackedClock(full,compact,height,width)){
     int remaining=height-(full?205:105);return Math.max(26,Math.min(clockFontSize(clock==8?39:43),remaining/2));
   }
   int w=width>0?width:(full?290:140);
   int usable=compact?Math.max(90,(w-24)/2):Math.max(94,w-20);
   int limit=Math.max(22,Math.round(usable*(clock==9?.28f:clock==8?.34f:.31f)));
   return Math.min(lockClockSize(full,compact,height,width),limit);
 }
 // Keep old face IDs and let the large clock adapt without reducing essential labels.
 int lockClockSize(boolean full,boolean compact,int height,int width){
   int w=width>0?width:(full?290:140),h=height>0?height:(full?206:100);
   int wanted=clockFontSize(compact?34:full?60:58);
   int usable=compact?Math.max(100,(w-20)/2):Math.max(100,w-16);
   int widthLimit=Math.max(28,Math.round(usable*.31f));
   int heightLimit=compact?35:full?Math.max(34,Math.min(68,h-170)):Math.max(32,Math.min(76,h-(showSecondary(false,h)?100:53)));
   return Math.max(28,Math.min(wanted,Math.min(widthLimit,heightLimit)));
 }
 int dateSize(boolean full,boolean compact,boolean occasion){return Math.max(14,fontSize(occasion?19:full?(compact?16:19):18));}
 int detailSize(boolean full,boolean compact,boolean occasion){return Math.max(13,fontSize(occasion?16:full&&compact?14:15));}
 int cellSize(int width){return width>0&&width<320?12:Math.min(16,Math.max(13,fontSize(14)));}
 int supportingSize(boolean compact){return Math.max(12,fontSize(compact?13:14));}
 boolean vividClock(){return clock==3||clock==4;}
 int analogDp(boolean full,boolean compact,int height){int wanted=size==0?38:size==2?72:54;int cap=height>0?Math.max(30,Math.min(wanted,height-(full?(compact?96:150):70))):wanted;return compact?Math.min(40,cap):cap;}
}
