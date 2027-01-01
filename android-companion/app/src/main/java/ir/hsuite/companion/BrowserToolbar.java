package ir.hsuite.companion;

/** Compact toolbar geometry shared by the native icon-only controls and tests. */
final class BrowserToolbar {
    static final int TARGET_DP=48,GUTTER_DP=6,NAV_GAP_DP=2,NAV_COUNT=6,ADDRESS_ICON_COUNT=3;
    private BrowserToolbar(){}
    static int navigationHitDp(int widthDp){return Math.max(0,(widthDp-2*GUTTER_DP-NAV_COUNT*NAV_GAP_DP)/NAV_COUNT);}
    static int addressWidthDp(int widthDp){return Math.max(0,widthDp-2*GUTTER_DP-ADDRESS_ICON_COUNT*TARGET_DP);}
    static int overviewColumns(int widthDp){return widthDp>=600?3:widthDp>=320?2:1;}
    static int overviewPreviewDp(int widthDp){return Math.max(96,Math.min(136,(widthDp-16)/overviewColumns(widthDp)*2/3));}
    static boolean canAddTab(int count){return count>=0&&count<BrowserLibrary.MAX_TABS;}
    static int neighborAfterClose(int index,int remaining){return remaining<=0?-1:Math.max(0,Math.min(index,remaining-1));}
    static String tabIcon(int count){return count>=1&&count<=3?"tabs"+count:"tabs";}
}
