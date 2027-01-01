package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public final class OfficialEpisodeDownloadTest {
    private static final String PAGE="https://telewebion.ir/episode/0x16d6fd16";
    private static final String FILE="https://dl.telewebion.ir/01234567-89ab-cdef-0123-456789abcdef/0x16d6fd16/480p/";

    @Test public void explicitOfficialTrackingCanonicalizesOnlyMatchedEpisode(){
        assertEquals(FILE,RemoteLink.officialEpisodeDownload(PAGE,FILE));
        assertEquals(FILE,RemoteLink.officialEpisodeDownload(PAGE,FILE+"?utm_source=app&utm_medium=direct"));
        assertEquals(FILE,RemoteLink.officialEpisodeDownload(PAGE+"/",FILE+"?utm_campaign=public%20preview"));
    }
    @Test public void rejectsCredentialsFragmentsSignedParametersAndQueryAmbiguity(){
        for(String suffix:new String[]{"?token=x","?signature=x","?auth=x","?session=x","?utm_source=app&token=x","?utm_source=x&utm_source=y","?%75tm_source=x","?utm_source=x;token=y","?utm_source=x%26token%3Dy","?utm_source=x%0a","#fragment","?","?utm_source","?download=1"}) {
            assertNull(suffix,RemoteLink.officialEpisodeDownload(PAGE,FILE+suffix));
        }
        assertNull(RemoteLink.officialEpisodeDownload(PAGE,FILE.replace("https://","https://user@")));
    }
    @Test public void failsClosedOnOtherPagesOriginsAndMalformedPaths(){
        for(String page:new String[]{"https://example.com/episode/0x16d6fd16","https://telewebion.ir.evil.com/episode/0x16d6fd16","http://telewebion.ir/episode/0x16d6fd16","https://telewebion.ir/episode/0x1","https://telewebion.ir/episode/%30x16d6fd16",PAGE+"/extra",null}) {
            assertNull(String.valueOf(page),RemoteLink.officialEpisodeDownload(page,FILE+"?utm_source=app"));
        }
        for(String target:new String[]{FILE.replace("dl.telewebion.ir","dl-siloo.telewebion.ir"),FILE.replace("dl.telewebion.ir","dl.telewebion.ir.evil.com"),FILE.replace("dl.telewebion.ir","dl.telewebion.ir:443"),FILE.replace("0x16d6fd16","0x1"),FILE.replace("480p","480p%2f.."),FILE.replace("480p/","480p/video.mp4"),FILE.replace("https://","http://")}) {
            assertNull(target,RemoteLink.officialEpisodeDownload(PAGE,target+"?utm_source=app"));
        }
    }
    @Test public void genericDirectAndSharedLinksRemainStrict(){
        try{RemoteLink.direct(FILE+"?utm_source=app");fail("Direct route must not strip queries");}catch(IllegalArgumentException expected){}
        assertNull(RemoteLink.singleSharedUrl(FILE+"?utm_source=app"));
        assertFalse(RemoteLink.explicitDownloadTarget(FILE+"?utm_source=app"));
    }
}
