package ir.hsuite.companion;

/** Per-widget style IDs; validate preference inputs and keep responsive rules deterministic. */
final class WidgetStyle {
 static final String[] PALETTES={"هماهنگ با برنامه","آبی نیمه‌شب","بنفش یاسی","کهربایی"};
 static final String[] FONTS={"فونت گوشی","وزیرمتن","استعداد","نسخ عربی"};
 static final String[] SIZES={"کوچک","معمولی","بزرگ"};
 static final String[] CLOCKS={"دیجیتال ۲۴ ساعته","دیجیتال ۱۲ ساعته","عقربه‌ای"};
 final int palette,font,size,clock;final boolean dense;
 WidgetStyle(int palette,int font,boolean dense){this(palette,font,dense,1,0);}
 WidgetStyle(int palette,int font,boolean dense,int size,int clock){this.palette=range(palette,PALETTES.length);this.font=range(font,FONTS.length);this.dense=dense;this.size=size>=0&&size<SIZES.length?size:1;this.clock=range(clock,CLOCKS.length);}
 private static int range(int value,int count){return value>=0&&value<count?value:0;}
 static final class Colors {final int top,bottom,ink,muted,accent,stroke;Colors(int t,int b,int i,int m,int a,int s){top=t;bottom=b;ink=i;muted=m;accent=a;stroke=s;}}
 Colors colors(boolean light){return switch(palette){
  case 1->new Colors(0xff254b79,0xff10223e,0xfff5faff,0xffd4e7ff,0xffa6dcff,0xff527bbb);
  case 2->new Colors(0xff50336e,0xff251b40,0xfffff8ff,0xffe8d4ff,0xffefd1ff,0xff9269be);
  case 3->new Colors(0xff5b421e,0xff302410,0xfffff9ed,0xfff6e0b6,0xffffd989,0xffaa8850);
  default->light?new Colors(0xffeafbf4,0xffbce7d7,0xff173d35,0xff385c54,0xff006b49,0xff478b76):new Colors(0xff265346,0xff0b2a25,0xfff4fff9,0xffc7e8db,0xff91f5b9,0xff689b80);
 };}
 boolean compactPrayer(int height){return dense||height>0&&height<185;}
 boolean showSecondary(boolean occasion,int height){return !dense&&(height<=0||height>=(occasion?105:145));}
 int fontSize(int base){int adjusted=Math.round(base*(size==0?.90f:size==2?1.13f:1f));return Math.max(10,adjusted-(font==3?1:0));}
 WidgetStyle fit(boolean full,int height,int width){int allowed=height>0&&height<(full?175:110)||width>0&&width<(full?290:150)?0:height>0&&height<(full?235:160)||width>0&&width<(full?320:190)?1:2;return new WidgetStyle(palette,font,dense,Math.min(size,allowed),clock);}
 boolean analog(int api){return clock==2&&api>=31;}
 String clockFormat(){return clock==1?"h:mm a":"HH:mm";}
 int analogDp(boolean full,boolean compact,int height){int wanted=size==0?38:size==2?72:54;int cap=height>0?Math.max(30,Math.min(wanted,height-(full?(compact?96:150):70))):wanted;return compact?Math.min(40,cap):cap;}
}
