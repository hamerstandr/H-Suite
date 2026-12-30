package ir.hsuite.companion;

/** Shared H Suite mobile visual tokens; opaque glass keeps text legible and avoids GPU blur. */
final class VisualTheme {
    final int background,surface,raised,ink,muted,accent,onAccent,stroke,disabledFill,disabledInk,focus,error;
    private VisualTheme(boolean light){
        background=light?0xffedf3fa:0xff0d192c;
        surface=light?0xfff9fcff:0xff192b42;
        raised=light?0xffe2edf5:0xff263b53;
        ink=light?0xff14263a:0xfff5f9ff;
        muted=light?0xff41576b:0xffb6cbe0;
        accent=light?0xff086d68:0xff84e5d9;
        onAccent=light?0xffffffff:0xff102c31;
        stroke=light?0xffc1d4e1:0xff4a627c;
        disabledFill=light?0xffdce6ed:0xff26384b;
        disabledInk=light?0xff536579:0xffa4b9cb;
        focus=light?0xff08716c:0xffa3f1e7;
        error=light?0xffa72f29:0xffffb2aa;
    }
    static VisualTheme of(boolean light){return new VisualTheme(light);}
    static boolean stackButtons(int widthDp,float fontScale){return widthDp<360||fontScale>1.15f;}
    static boolean wideTiles(int widthDp,float fontScale){return widthDp>=500&&fontScale<=1.15f;}
    static double contrast(int a,int b){double x=luminance(a),y=luminance(b);return (Math.max(x,y)+.05)/(Math.min(x,y)+.05);}
    private static double luminance(int c){return .2126*channel((c>>16)&255)+.7152*channel((c>>8)&255)+.0722*channel(c&255);}
    private static double channel(int c){double x=c/255.0;return x<=.04045?x/12.92:Math.pow((x+.055)/1.055,2.4);}
}
