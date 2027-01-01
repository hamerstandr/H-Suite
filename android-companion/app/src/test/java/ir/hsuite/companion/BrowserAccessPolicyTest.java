package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public class BrowserAccessPolicyTest {
    @Test public void freshOrDisconnectedPhoneBrowserIsNotDisabledByPcWork(){
        assertTrue(BrowserAccessPolicy.toolbarEnabled(true,false,true));
        assertTrue(BrowserAccessPolicy.toolbarEnabled(true,false,false));
        assertFalse(BrowserAccessPolicy.toolbarEnabled(true,true,true));
        assertFalse(BrowserAccessPolicy.toolbarEnabled(false,false,true));
        assertTrue(BrowserAccessPolicy.preserveBrowserOnDisconnect(true));
    }
    @Test public void trustedAutoReconnectCannotReplaceOpenBrowser(){
        assertTrue(BrowserAccessPolicy.allowTrustedReconnect(false,false,false,true));
        assertFalse(BrowserAccessPolicy.allowTrustedReconnect(true,false,false,true));
        assertFalse(BrowserAccessPolicy.allowTrustedReconnect(false,true,false,true));
        assertFalse(BrowserAccessPolicy.allowTrustedReconnect(false,false,true,true));
        assertFalse(BrowserAccessPolicy.allowTrustedReconnect(false,false,false,false));
    }
    @Test public void remoteDownloadRequiresCurrentUsableSessionAndCapability(){
        assertFalse(BrowserAccessPolicy.remoteDownloadReady(false,false,1000,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadReady(true,true,1000,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadReady(true,false,0,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadReady(true,false,1000,false));
        assertTrue(BrowserAccessPolicy.remoteDownloadReady(true,false,1000,true));
    }
    @Test public void downloadPermissionMissingIsDistinctFromDisconnectedOrExpired(){
        assertTrue(BrowserAccessPolicy.remoteDownloadPermissionMissing(true,false,1000,false,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadPermissionMissing(false,false,1000,false,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadPermissionMissing(true,true,1000,false,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadPermissionMissing(true,false,0,false,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadPermissionMissing(true,false,1000,true,true));
        assertFalse(BrowserAccessPolicy.remoteDownloadPermissionMissing(true,false,1000,false,false));
    }
    @Test public void popupsRequireCurrentTabExplicitGestureNotScriptOrDialog(){
        assertTrue(BrowserAccessPolicy.allowPopup(true,false,true,false));
        assertFalse(BrowserAccessPolicy.allowPopup(false,false,true,false));
        assertFalse(BrowserAccessPolicy.allowPopup(true,true,true,false));
        assertFalse(BrowserAccessPolicy.allowPopup(true,false,false,false));
        assertFalse(BrowserAccessPolicy.allowPopup(true,false,true,true));
    }
    @Test public void phoneNetworkIsSeparateFromOptionalComputer(){
        assertEquals(BrowserAccessPolicy.PhoneNetwork.AVAILABLE,BrowserAccessPolicy.phoneNetwork(true,true,true));
        assertEquals(BrowserAccessPolicy.PhoneNetwork.OFFLINE,BrowserAccessPolicy.phoneNetwork(true,false,false));
        assertEquals(BrowserAccessPolicy.PhoneNetwork.OFFLINE,BrowserAccessPolicy.phoneNetwork(true,true,false));
        assertEquals(BrowserAccessPolicy.PhoneNetwork.UNKNOWN,BrowserAccessPolicy.phoneNetwork(false,false,false));
    }
}
