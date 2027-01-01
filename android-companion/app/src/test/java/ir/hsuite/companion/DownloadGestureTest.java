package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public final class DownloadGestureTest {
    private static final String PAGE="https://telewebion.ir/episode/0xabc";
    private static final String URL="https://dl.telewebion.ir/01234567-89ab-cdef-0123-456789abcdef/0xabc/480p/";
    @Test public void nativeTapOneShotAndFresh(){
        DownloadGesture g=new DownloadGesture();
        g.tap(PAGE,100);
        assertEquals(URL,g.takeOfficial(URL+"?utm_source=app",110));
        assertNull(g.takeOfficial(URL,111));
        g.tap(PAGE,100);
        assertNull(g.takeOfficial(URL,100+DownloadGesture.MAX_AGE_MS+1));
        g.tap(PAGE,100);g.clear();assertNull(g.takeOfficial(URL,110));
    }
    @Test public void unrecognizedAndSignedNeverNormalize(){
        DownloadGesture g=new DownloadGesture();
        g.tap(PAGE,100);assertNull(g.takeOfficial(URL+"?token=private",101));
        g.tap(PAGE,100);assertNull(g.takeOfficial(URL.replace("dl.telewebion.ir","dl-siloo.telewebion.ir")+"?signature=private",101));
        g.tap(PAGE,100);assertNull(g.takeOfficial(URL.replace("0xabc","0xdef"),101));
        g.tap("https://example.org/episode/0xabc",100);assertNull(g.takeOfficial(URL,101));
    }
    @Test public void transientCdnCannotBeSuppliedDirectly(){
        try{RemoteLink.direct(URL.replace("dl.telewebion.ir","dl-siloo.telewebion.ir"));fail("Temporary CDN refused");}catch(IllegalArgumentException expected){}
    }
    @Test public void textNavigationRemainsNormalUnlessExplicitlySelected(){
        String text="https://example.org/hello.txt";
        assertFalse(RemoteLink.explicitDownloadTarget(text));
        assertTrue(RemoteLink.explicitTextTarget(text));
        assertFalse(RemoteLink.explicitTextTarget(text+"?token=private"));
        assertFalse(RemoteLink.explicitTextTarget("https://example.org/page"));
    }
}
