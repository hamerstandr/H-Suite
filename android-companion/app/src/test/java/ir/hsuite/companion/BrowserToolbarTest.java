package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public final class BrowserToolbarTest {
 @Test public void compactTargetsAndAddressRemainUseful(){for(int width:new int[]{320,360,393,480,600}){assertTrue(BrowserToolbar.navigationHitDp(width)>=BrowserToolbar.TARGET_DP);assertTrue(BrowserToolbar.addressWidthDp(width)>=148);}}
 @Test public void tabsExposeBoundedOriginalCountBadges(){assertEquals("tabs",BrowserToolbar.tabIcon(0));assertEquals("tabs1",BrowserToolbar.tabIcon(1));assertEquals("tabs2",BrowserToolbar.tabIcon(2));assertEquals("tabs3",BrowserToolbar.tabIcon(3));assertEquals("tabs",BrowserToolbar.tabIcon(4));}
}
