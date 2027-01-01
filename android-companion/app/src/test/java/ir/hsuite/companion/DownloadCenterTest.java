package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public class DownloadCenterTest {
    @Test public void pauseAndResumeRequireServerCapabilityAndCorrectState(){
        assertTrue(new RemoteDownloadItem(1,"file.zip",100L,"downloading",20L,true,false,false,false,false,true,false).canPause());
        assertTrue(new RemoteDownloadItem(1,"file.zip",100L,"paused",20L,true,false,false,true,false,false,true).canResume());
        assertFalse(new RemoteDownloadItem(1,"file.zip",100L,"completed",100L,true,true,false,true,true,true,true).canPause());
        assertFalse(new RemoteDownloadItem(1,"file.zip",100L,"completed",100L,true,true,false,true,true,true,true).canResume());
        assertFalse(new RemoteDownloadItem(1,"file.zip",100L,"paused",20L,true,false,false,true,false).canResume());
        assertFalse(new RemoteDownloadItem(1,"file.zip",100L,"downloading",20L,false,false,false,false,false,true,true).canPause());
    }
    @Test public void renameRequiresCompletedServerPermission(){
        assertTrue(new RemoteDownloadItem(1,"file.txt",100L,"completed",100L,true,true,false,true,true,false,false,true).canRename());
        assertFalse(new RemoteDownloadItem(1,"file.txt",100L,"downloading",10L,true,false,false,false,false,true,false,true).canRename());
        assertFalse(new RemoteDownloadItem(1,"file.txt",100L,"completed",100L,true,true,false,true,true,false,false,false).canRename());
        assertTrue(Pairing.allowedPath("/download-center/7/rename"));
        assertFalse(Pairing.allowedPath("/download-center/7/rename/escape"));
        assertFalse(Pairing.allowedPath("/download-center/7/rename?file=x"));
    }
    @Test public void exactPathsOnly(){
        assertTrue(Pairing.allowedPath("/download-center/7/pause"));
        assertTrue(Pairing.allowedPath("/download-center/7/resume"));
        assertFalse(Pairing.allowedPath("/download-center/7/pause?token=x"));
        assertFalse(Pairing.allowedPath("/download-center/7/resume/8"));
        String token="A".repeat(48);
        for(String p:new String[]{"/download-center","/download-center/enqueue","/download-center/3/remove","/download-center/0/delete","/download-center/5/file","/download-center/7/stream","/download-center/7/stream/"+token})assertTrue(p,Pairing.allowedPath(p));
        for(String p:new String[]{"/download-center/../../file","/download-center/1/stream/"+token+"?x=1","/download-center/-1/delete","/download-center/%2e%2e/file","/download-center/1/stream/a","/download-center/1/stream/"+"a".repeat(48),"/download-center/1/file/0","/download-center/1/remove#x"})assertFalse(p,Pairing.allowedPath(p));
        assertTrue(ManagedStreamLease.validToken(token));assertFalse(ManagedStreamLease.validToken("A".repeat(47)));assertFalse(ManagedStreamLease.validToken("x".repeat(48)));
    }
    @Test public void directDownloadPolicyRejectsSecretsAndProtectedStreams(){
        assertEquals("https://example.org/file.zip",RemoteLink.direct("https://example.org/file.zip"));
        assertEquals("http://example.org/file.zip",RemoteLink.direct("http://example.org/file.zip"));
        for(String u:new String[]{"https://example.org/file?q=1","https://example.org/file#s","https://user:pass@example.org/a","https://localhost/a","https://127.0.0.1/a","https://192.168.0.1/a","https://[::1]/a","https://private.local/a","https://server.home.arpa/a","https://example.org:8080/a","file:///tmp/file","blob:https://example.org/123","javascript:alert(1)","data:text/plain,x","https://www.youtube.com/watch","https://youtu.be/id","https://r1.googlevideo.com/video","https://test.youtube-nocookie.com/embed/id","https://example.org/hidden%2em3u8","https://example.org/video.mpd","https://example.org/list.M3U","https://example.org/a\nx"}){
            try{RemoteLink.direct(u);fail("accepted "+u);}catch(IllegalArgumentException expected){}
        }
    }
    @Test public void explicitFileSelectionDoesNotConfusePlayerPagesOrSecrets(){
        assertTrue(RemoteLink.explicitDownloadTarget("https://www.namasha.com/example/dl/480/file.mp4"));
        assertTrue(RemoteLink.explicitDownloadTarget("https://dl.telewebion.ir/12345678-1234-1234-1234-123456789abc/0x1234/360p/"));
        assertTrue(RemoteLink.explicitDownloadTarget("https://example.org/archive.zip"));
        assertTrue(RemoteLink.playbackPage("https://www.namasha.com/v/example"));
        assertTrue(RemoteLink.playbackPage("https://telewebion.ir/episode/0x1234"));
        assertFalse(RemoteLink.explicitDownloadTarget("https://www.namasha.com/v/example"));
        assertFalse(RemoteLink.explicitDownloadTarget("https://telewebion.ir/episode/0x1234"));
        assertFalse(RemoteLink.explicitDownloadTarget("https://example.org/video.mp4?secret=x"));
        assertFalse(RemoteLink.explicitDownloadTarget("https://dl-siloo.telewebion.ir/file.mp4?fixture=x"));
        assertFalse(RemoteLink.explicitDownloadTarget("https://youtube.com/file.mp4"));
        assertFalse(RemoteLink.explicitDownloadTarget("https://localhost/private.mp4"));
    }
    @Test public void shareRequiresExactlyOneValidUrl(){
        assertEquals("https://example.org/file.zip",RemoteLink.singleSharedUrl("test https://example.org/file.zip"));
        assertNull(RemoteLink.singleSharedUrl("https://example.org/file.zip https://other.example/file"));
        assertNull(RemoteLink.singleSharedUrl("https://example.org/file?token=secret"));
        assertNull(RemoteLink.singleSharedUrl("ordinary clipboard text"));
        assertTrue(RemoteLink.validSharedText("ordinary clipboard text"));
        assertFalse(RemoteLink.validSharedText("    "));
        assertFalse(RemoteLink.validSharedText("x".repeat(8193)));
    }
    @Test public void normalBrowserNavigationIsSeparate(){
        assertEquals("https://example.org/page?a=b",RemoteLink.navigation("https://example.org/page?a=b"));
        assertEquals("https://example.org",RemoteLink.address("example.org"));
        assertTrue(RemoteLink.address("some search words").startsWith("https://www.google.com/search?q="));
        try{RemoteLink.navigation("http://example.org");fail("accepted insecure browser");}catch(IllegalArgumentException expected){}
        try{RemoteLink.address("file:///tmp/file");fail("accepted local browser");}catch(IllegalArgumentException expected){}
    }
    @Test public void remoteRowFlagsAreIndependent(){
        RemoteDownloadItem active=new RemoteDownloadItem(3,"file.zip",100,"downloading",30,true,false,false,false,false);
        assertEquals(30,active.progress());assertFalse(active.canReceive());assertFalse(active.canStream());assertFalse(active.canRemove());assertFalse(active.canDelete());
        RemoteDownloadItem audio=new RemoteDownloadItem(4,"track.m4b",100,"completed",100,true,true,true,true,true);
        assertTrue(audio.canStream());assertTrue(audio.isAudio());assertFalse(audio.isVideo());assertTrue(audio.canReceive());assertTrue(audio.canRemove());assertTrue(audio.canDelete());
        RemoteDownloadItem video=new RemoteDownloadItem(5,"movie.mp4",500,"completed",500,true,true,true,true,true);
        assertTrue(video.isVideo());assertTrue(video.canStream());
        RemoteDownloadItem unknown=new RemoteDownloadItem(6,"file.zip",0,"downloading",200,true,false,false,false,false);
        assertEquals(-1,unknown.progress());
        RemoteDownloadItem removed=new RemoteDownloadItem(7,"movie.mp4",500,"missing",500,true,false,false,true,false);
        assertTrue(removed.canRemove());assertFalse(removed.canStream());assertFalse(removed.canDelete());
        RemoteDownloadItem stale=new RemoteDownloadItem(8,"file.exe",100,"completed",100,true,true,true,true,true);
        assertFalse(stale.canStream());
    }
    @Test public void rangeMediaMimesBounded()throws Exception{
        AudioRange valid=AudioRange.check("bytes 0-99/100","video/mp4",0,131071,100,100,true);assertEquals(100,valid.total);
        AudioRange.check("bytes 0-99/100","audio/mp4",0,131071,100,100,false);
        try{AudioRange.check("bytes 0-99/100","video/mp4",0,131071,100,100,false);fail();}catch(java.io.IOException expected){}
        try{AudioRange.check("bytes 0-99/101","video/mp4",0,131071,100,100,true);fail();}catch(java.io.IOException expected){}
        try{AudioRange.check("bytes 0-99/100","text/html",0,131071,100,100,true);fail();}catch(java.io.IOException expected){}
    }
}
