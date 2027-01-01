package ir.hsuite.companion;

import org.junit.Test;
import static org.junit.Assert.*;

public final class DownloadOfferTest {
    @Test public void publicDirectCanOpenStartDialog(){
        String url="https://example.org/file.txt";
        DownloadOffer result=DownloadOffer.classify(url);
        assertTrue(result.canStart());assertEquals(url,result.direct);assertNull(result.unavailable);
    }
    @Test public void invalidOffersAreDisabledAndNeverExposeCandidate(){
        for(String url:new String[]{"https://example.org/file.zip?token=secret","https://dl-siloo.telewebion.ir/secret","https://user:secret@example.org/file","https://example.org/live.m3u8","https://youtube.com/watch?v=secret","blob:https://example.org/secret"}){
            DownloadOffer result=DownloadOffer.classify(url);
            assertFalse(result.canStart());assertNull(result.direct);assertEquals(DownloadOffer.Unavailable.NOT_PUBLIC_DIRECT,result.unavailable);
        }
    }
    @Test public void playbackAndEmptyOffersHaveDistinctReason(){
        assertEquals(DownloadOffer.Unavailable.NO_LINK,DownloadOffer.classify(null).unavailable);
        assertEquals(DownloadOffer.Unavailable.NO_LINK,DownloadOffer.classify(" ").unavailable);
        assertEquals(DownloadOffer.Unavailable.PLAYBACK_PAGE,DownloadOffer.classify("https://telewebion.ir/episode/0xabc").unavailable);
        assertEquals(DownloadOffer.Unavailable.PLAYBACK_PAGE,DownloadOffer.classify("https://www.namasha.com/v/abc").unavailable);
    }
}
