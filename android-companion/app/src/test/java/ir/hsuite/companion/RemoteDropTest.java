package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public class RemoteDropTest {
    @Test public void onlyExactNativeDownloadPaths() {
        assertTrue(Pairing.allowedPath("/downloads"));
        assertTrue(Pairing.allowedPath("/download/0"));
        for(String p : new String[]{"/download/../","/download/-1","/download/1/2","/download/","//downloads","/downloads?x=1","/download/%2e%2e","/download/1#fragment"})
            assertFalse(p,Pairing.allowedPath(p));
    }
    @Test public void onlyCompleteBoundedFileReceivable() {
        assertTrue(new RemoteDownloadItem(1,"a.zip",200L,"completed").canReceive());
        assertFalse(new RemoteDownloadItem(1,"a.zip",200L,"paused").canReceive());
        assertFalse(new RemoteDownloadItem(1,"a.zip",0,"completed").canReceive());
        assertFalse(new RemoteDownloadItem(1,"a.zip",Session.LIMIT+1L,"completed").canReceive());
    }
    @Test public void invalidMetadataRejected() {
        for(Object x : new Object[]{"1",1.0,-1L,true,Long.MAX_VALUE}) {
            try { new RemoteDownloadItem(x,"safe.txt",100,"completed"); fail("accepted ID "+x); } catch(IllegalArgumentException expected) {}
        }
        try { new RemoteDownloadItem(1,"safe.txt",100.5,"completed"); fail("accepted fractional size"); } catch(IllegalArgumentException expected) {}
        try { new RemoteDownloadItem(1,"safe.txt",100,"verified-unrecognized"); fail("accepted unknown state"); } catch(IllegalArgumentException expected) {}
    }
    @Test public void filenameIndependentOfUrlAndSanitized() {
        assertEquals("a_b_c",RemoteDownloadItem.safeName("a/b\\c","fallback"));
        assertEquals("fallback",RemoteDownloadItem.safeName("..","fallback"));
        assertEquals("a_b",RemoteDownloadItem.safeName("a\u202Eb","fallback"));
    }
    @Test public void onlyPairedDocumentFlowMayKeepPlayback() {
        DocumentFlow f=new DocumentFlow();
        assertFalse(f.pending());
        assertFalse(f.begin(99,1));
        assertTrue(f.begin(11,2));
        assertTrue(f.pending());
        assertFalse(f.begin(12,2));
        assertFalse(f.finish(12,2));
        assertTrue(f.pending());
        assertFalse(f.finish(11,3));
        assertFalse(f.pending());
        assertTrue(f.begin(12,3));
        assertTrue(f.finish(12,3));
        assertFalse(f.pending());
        assertTrue(f.begin(11,4));f.reset();
        assertFalse(f.pending());
    }
}