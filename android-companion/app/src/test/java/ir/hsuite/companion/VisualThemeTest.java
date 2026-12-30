package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

/** Contrast and adaptive-layout checks use the actual palette used by MainActivity. */
public final class VisualThemeTest {
    @Test public void accessibleDarkAndLightText(){
        for(boolean light:new boolean[]{false,true}){
            VisualTheme t=VisualTheme.of(light);
            for(int bg:new int[]{t.background,t.surface,t.raised}){
                assertTrue("main text",VisualTheme.contrast(t.ink,bg)>=4.5);
                assertTrue("secondary text",VisualTheme.contrast(t.muted,bg)>=4.5);
                assertTrue("accent text",VisualTheme.contrast(t.accent,bg)>=4.5);
                assertTrue("error text",VisualTheme.contrast(t.error,bg)>=4.5);
                assertTrue("visible focus",VisualTheme.contrast(t.focus,bg)>=3);
            }
            assertTrue("primary button",VisualTheme.contrast(t.onAccent,t.accent)>=4.5);
            assertTrue("disabled status stays readable",VisualTheme.contrast(t.disabledInk,t.disabledFill)>=4.5);
        }
    }
    @Test public void controlsStackForCompactAndLargeText(){
        assertTrue(VisualTheme.stackButtons(320,1.0f));
        assertTrue(VisualTheme.stackButtons(480,1.3f));
        assertFalse(VisualTheme.stackButtons(393,1.0f));
        assertFalse(VisualTheme.wideTiles(393,1.0f));
        assertTrue(VisualTheme.wideTiles(600,1.0f));
        assertFalse(VisualTheme.wideTiles(600,1.5f));
    }
}
