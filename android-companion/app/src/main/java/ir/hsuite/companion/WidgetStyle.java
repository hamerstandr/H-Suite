package ir.hsuite.companion;

/** Per-widget style IDs; validate preference inputs and keep responsive rules deterministic. */
final class WidgetStyle {
 static final String[] PALETTES={"هماهنگ با برنامه","آبی نیمه‌شب","بنفش یاسی","کهربایی"};
 static final String[] FONTS={"فونت گوشی","وزیرمتن","استعداد","نسخ عربی"};
 final int palette,font;final boolean dense;
 WidgetStyle(int palette,int font,boolean dense){this.palette=range(palette,PALETTES.length);this.font=range(font,FONTS.length);this.dense=dense;}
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
 int fontSize(int base){return font==3?Math.max(10,base-1):base;}
}
