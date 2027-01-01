package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public final class OfficialPublicMetadataTest {
    private static final String ID="0x16d70c60";
    private static final String PAGE="https://telewebion.ir/episode/"+ID;
    private static final String FILE="https://dl.telewebion.ir/01234567-89ab-cdef-0123-456789abcdef/"+ID+"/480p/";
    private static final String QUERY="?coid="+ID+"&ql=480p&dl=telewebion.ir%2Fepisode%2F"+ID+"&up=home";
    @Test public void exactScreenshotShapeAcceptedAndPreserved(){
        assertEquals(FILE+QUERY,RemoteLink.direct(FILE+QUERY));
        assertEquals(FILE+QUERY,RemoteLink.officialEpisodeDownload(PAGE,FILE+QUERY));
        assertTrue(RemoteLink.explicitDownloadTarget(FILE+QUERY));
        assertEquals(FILE+QUERY,RemoteLink.singleSharedUrl(FILE+QUERY));
        assertTrue(DownloadOffer.classify(FILE+QUERY).canStart());
        String reordered=FILE+"?up=home&ql=480p&coid="+ID+"&dl=telewebion.ir%2Fepisode%2F"+ID;
        assertEquals(reordered,RemoteLink.direct(reordered));
    }
    @Test public void exactScopeAndFieldsFailClosed(){
        for(String target:new String[]{
            FILE+QUERY+"&token=private",FILE+QUERY+"&coid="+ID,FILE+QUERY.replace("coid="+ID,"coid=0x1"),
            FILE+QUERY.replace("ql=480p","ql=720p"),FILE+QUERY.replace("%2F"+ID,"%2F0x1"),
            FILE+QUERY.replace("%2F","%252F"),FILE+QUERY.replace("%2F","/"),FILE+QUERY.replace("%2F","%2f"),
            FILE+QUERY.replace("up=home","up=other"),FILE+QUERY.replace("coid=","%63oid="),
            FILE+QUERY.replace("&up=home",""),FILE+QUERY+"#fragment",FILE.replace("https://","http://")+QUERY,
            FILE.replace("dl.telewebion.ir","dl.telewebion.ir.evil.example")+QUERY,
            FILE.replace("dl.telewebion.ir","dl.telewebion.ir:443")+QUERY,
            FILE.replace("/"+ID+"/","/"+ID+"/../"+ID+"/")+QUERY,
            FILE.replace("dl.telewebion.ir","dl-siloo.telewebion.ir")+QUERY}){
            assertNull(RemoteLink.singleSharedUrl(target));
            assertFalse(RemoteLink.explicitDownloadTarget(target));
            assertFalse(DownloadOffer.classify(target).canStart());
            assertNull(RemoteLink.officialEpisodeDownload(PAGE,target));
        }
    }
    @Test public void userTapStillMatchesEpisodeAndTextLinksRemainOrdinary(){
        DownloadGesture gesture=new DownloadGesture();
        gesture.tap(PAGE,100);
        assertEquals(FILE+QUERY,gesture.takeOfficial(FILE+QUERY,101));
        gesture.tap("https://telewebion.ir/episode/0x1",100);
        assertNull(gesture.takeOfficial(FILE+QUERY,101));
        String normal="https://example.org/test.txt";
        assertEquals(normal,RemoteLink.direct(normal));
        assertTrue(RemoteLink.explicitTextTarget(normal));
        assertFalse(RemoteLink.explicitDownloadTarget(normal));
        assertFalse(DownloadOffer.classify(normal+"?token=x").canStart());
    }
}
