package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public class ScreenshotPolicyTest {
    @Test public void ordinaryBrowserOnlyWhenVisibleAndMounted() {
        for (boolean browser : new boolean[]{false, true})
            for (boolean foreground : new boolean[]{false, true})
                for (boolean mounted : new boolean[]{false, true})
                    assertEquals(browser && foreground && mounted,
                        ScreenshotPolicy.browserAllowed(browser, foreground, mounted));
    }
}
