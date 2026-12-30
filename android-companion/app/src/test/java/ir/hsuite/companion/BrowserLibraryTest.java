package ir.hsuite.companion;

import org.junit.Test;
import java.util.List;
import java.util.ArrayList;
import static org.junit.Assert.*;

public class BrowserLibraryTest {
    @Test public void originNeverRetainsPagePathQueryOrFragment(){
        assertEquals("https://example.org/",BrowserLibrary.origin("https://example.org/account/reset?a=private#secret"));
        assertEquals("https://example.org:443/",BrowserLibrary.origin("https://example.org:443/safe"));
        assertNull(BrowserLibrary.origin("http://example.org/"));
        assertNull(BrowserLibrary.origin("https://user:pass@example.org/"));
        assertNull(BrowserLibrary.origin("https://192.168.0.1/"));
        assertNull(BrowserLibrary.origin(null));
    }
    @Test public void explicitBookmarkRefusesSensitiveOrUnsupportedLinks(){
        assertEquals("https://example.org/puzzles",BrowserLibrary.safeUrl("https://example.org/puzzles"));
        for(String url:new String[]{"https://example.org/?token=x","https://example.org/#secret","https://example.org:8080/page","https://test.local/path","file:///sdcard/a","javascript:alert(1)","data:text/html,hello"})assertNull(url,BrowserLibrary.safeUrl(url));
    }
    @Test public void collectionIsBoundedDeduplicatedAndMostRecentFirst(){
        List<String> rows=new ArrayList<>();
        for(int i=0;i<BrowserLibrary.MAX_BOOKMARKS+10;i++)rows=BrowserLibrary.prepend(rows,"https://example.org/"+i,BrowserLibrary.MAX_BOOKMARKS);
        assertEquals(BrowserLibrary.MAX_BOOKMARKS,rows.size());
        String first=rows.get(0),second=rows.get(1);
        rows=BrowserLibrary.prepend(rows,second,BrowserLibrary.MAX_BOOKMARKS);
        assertEquals(second,rows.get(0));assertEquals(first,rows.get(1));
        assertEquals(BrowserLibrary.MAX_BOOKMARKS,rows.size());
        assertEquals(rows,BrowserLibrary.read(BrowserLibrary.write(rows,BrowserLibrary.MAX_BOOKMARKS),BrowserLibrary.MAX_BOOKMARKS));
    }
    @Test public void corruptPrefsAreFiltered(){
        String raw="https://example.org/a\nhttps://example.org/a\nhttps://example.org/?q=secret\nhttp://example.org/b\nfile:///etc/a\nhttps://test.example.net/";
        assertEquals(List.of("https://example.org/a","https://test.example.net/"),BrowserLibrary.read(raw,8));
        assertEquals(List.of(),BrowserLibrary.read("x".repeat(10_000),2));
        assertEquals(List.of(),BrowserLibrary.read(null,8));assertEquals(3,BrowserLibrary.MAX_TABS);
    }
    @Test public void downloadAndNavigationPolicyRemainSeparate(){
        assertEquals("https://example.org/page?q=public",RemoteLink.navigation("https://example.org/page?q=public"));
        assertNull(BrowserLibrary.safeUrl("https://example.org/page?q=public"));
        try{RemoteLink.direct("https://example.org/page?q=public");fail();}catch(IllegalArgumentException expected){}
        assertEquals("https://example.org/file.zip",RemoteLink.direct("https://example.org/file.zip"));
        try{RemoteLink.direct("https://www.youtube.com/watch");fail();}catch(IllegalArgumentException expected){}
    }
}
