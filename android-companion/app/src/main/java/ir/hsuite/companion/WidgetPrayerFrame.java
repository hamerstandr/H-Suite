package ir.hsuite.companion;

/** Shared theme-aware frames for the prayer grid, independent of time label order. */
final class WidgetPrayerFrame {
 private WidgetPrayerFrame(){}
 private static final int[][] FRAMES={{R.drawable.widget_prayer_group_glassdark,R.drawable.widget_prayer_cell_glassdark,R.drawable.widget_prayer_next_glassdark},{R.drawable.widget_prayer_group_glasslight,R.drawable.widget_prayer_cell_glasslight,R.drawable.widget_prayer_next_glasslight},{R.drawable.widget_prayer_group_blue,R.drawable.widget_prayer_cell_blue,R.drawable.widget_prayer_next_blue},{R.drawable.widget_prayer_group_plum,R.drawable.widget_prayer_cell_plum,R.drawable.widget_prayer_next_plum},{R.drawable.widget_prayer_group_amber,R.drawable.widget_prayer_cell_amber,R.drawable.widget_prayer_next_amber},{R.drawable.widget_prayer_group_sky,R.drawable.widget_prayer_cell_sky,R.drawable.widget_prayer_next_sky},{R.drawable.widget_prayer_group_rose,R.drawable.widget_prayer_cell_rose,R.drawable.widget_prayer_next_rose}};
 private static int palette(WidgetStyle style,boolean light){return style.palette==0?(light?1:0):style.palette+1;}
 static int group(WidgetStyle style,boolean light){return style.groupPrayerFrame()?FRAMES[palette(style,light)][0]:0;}
 static int cell(WidgetStyle style,boolean light,boolean next){return style.cellPrayerFrame()?FRAMES[palette(style,light)][next?2:1]:0;}
}
