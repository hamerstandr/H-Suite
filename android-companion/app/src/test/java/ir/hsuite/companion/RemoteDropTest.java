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
    @Test public void progressReportsExactBytesAndRejectsShortTransfer() throws Exception {
        byte[] bytes=new byte[243005];
        java.util.Arrays.fill(bytes,(byte)23);
        java.io.ByteArrayOutputStream out=new java.io.ByteArrayOutputStream();
        java.util.ArrayList<Long> updates=new java.util.ArrayList<>();
        Session.copy(new java.io.ByteArrayInputStream(bytes),out,bytes.length,true,(done,total)->{assertEquals(bytes.length,total);updates.add(done);},bytes.length);
        assertArrayEquals(bytes,out.toByteArray());
        assertFalse(updates.isEmpty());assertEquals(bytes.length,updates.get(updates.size()-1).longValue());
        try{Session.copy(new java.io.ByteArrayInputStream(new byte[3]),new java.io.ByteArrayOutputStream(),7,true,null,7);fail("short transfer accepted");}catch(java.io.IOException expected){}
        try{Session.copy(new java.io.ByteArrayInputStream(new byte[8]),new java.io.ByteArrayOutputStream(),7,true,null,7);fail("oversized transfer accepted");}catch(java.io.IOException expected){}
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