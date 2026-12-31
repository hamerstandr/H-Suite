package ir.hsuite.companion;

/** Compact toolbar geometry shared by the native icon-only controls and tests. */
final class BrowserToolbar {
    static final int TARGET_DP=48,GUTTER_DP=6,NAV_GAP_DP=2,NAV_COUNT=5,ADDRESS_ICON_COUNT=3;
    private BrowserToolbar(){}
    static int navigationHitDp(int widthDp){return Math.max(0,(widthDp-2*GUTTER_DP-NAV_COUNT*NAV_GAP_DP)/NAV_COUNT);}
    static int addressWidthDp(int widthDp){return Math.max(0,widthDp-2*GUTTER_DP-ADDRESS_ICON_COUNT*TARGET_DP);}
    static String tabIcon(int count){return count>=1&&count<=3?"tabs"+count:"tabs";}
}
