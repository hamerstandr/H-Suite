package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public final class BrowserToolbarTest {
 @Test public void compactTargetsAndAddressRemainUseful(){for(int width:new int[]{320,360,393,480,600}){assertTrue(BrowserToolbar.navigationHitDp(width)>=BrowserToolbar.TARGET_DP);assertTrue(BrowserToolbar.addressWidthDp(width)>=148);}}
 @Test public void tabsExposeBoundedOriginalCountBadges(){assertEquals("tabs",BrowserToolbar.tabIcon(0));assertEquals("tabs1",BrowserToolbar.tabIcon(1));assertEquals("tabs2",BrowserToolbar.tabIcon(2));assertEquals("tabs3",BrowserToolbar.tabIcon(3));assertEquals("tabs",BrowserToolbar.tabIcon(4));}
 @Test public void overviewUsesAdaptiveColumnsAndNeverExceedsTabLimit(){
   assertEquals(1,BrowserToolbar.overviewColumns(280));assertEquals(2,BrowserToolbar.overviewColumns(320));
   assertEquals(2,BrowserToolbar.overviewColumns(393));assertEquals(3,BrowserToolbar.overviewColumns(600));
   assertTrue(BrowserToolbar.canAddTab(0));assertTrue(BrowserToolbar.canAddTab(2));assertFalse(BrowserToolbar.canAddTab(3));assertFalse(BrowserToolbar.canAddTab(-1));
 }
 @Test public void cardsStayCompactAndResponsive(){for(int width:new int[]{280,320,360,393,480,600,840}){assertTrue(BrowserToolbar.overviewPreviewDp(width)>=96);assertTrue(BrowserToolbar.overviewPreviewDp(width)<=136);}}
 @Test public void closePreservesNearestTab(){
   assertEquals(0,BrowserToolbar.neighborAfterClose(0,2));assertEquals(1,BrowserToolbar.neighborAfterClose(1,2));
   assertEquals(1,BrowserToolbar.neighborAfterClose(2,2));assertEquals(-1,BrowserToolbar.neighborAfterClose(0,0));
 }
}
