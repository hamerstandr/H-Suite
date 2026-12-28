package ir.hsuite.companion;
import org.junit.Test;
import java.io.IOException;
import static org.junit.Assert.*;
public class AudioRangeTest {
    @Test public void validPartialAndFinalRanges() throws Exception {
        assertEquals(200000,AudioRange.check("bytes 0-131071/200000","audio/mpeg",0,131071,131072,-1).total);
        assertEquals(199999,AudioRange.check("bytes 131072-199999/200000","audio/wav",131072,262143,68928,200000).end);
        assertEquals(7,AudioRange.check("bytes 0-6/7","audio/mp4",0,131071,7,-1).total);
    }
    private void rejects(String range,String mime,long begin,long end,long count,long total){
        try{AudioRange.check(range,mime,begin,end,count,total);fail("Expected denial");}catch(IOException expected){}
    }
    @Test public void malformedAndChangedRangeDenied(){
        rejects("bytes 1-131071/200000","audio/mpeg",0,131071,131071,-1);
        rejects("bytes 0-99/200000","audio/mpeg",0,131071,100,-1);
        rejects("bytes 0-131071/200000","audio/mpeg",0,131071,131071,-1);
        rejects("bytes 0-131071/200001","audio/mpeg",0,131071,131072,200000);
        rejects("bytes 0-131071/268435457","audio/wav",0,131071,131072,-1);
        rejects("bytes 0-131071/200000","text/html",0,131071,131072,-1);
        rejects("bytes 0-131071/*","audio/wav",0,131071,131072,-1);
    }
}