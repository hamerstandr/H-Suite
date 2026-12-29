package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class PlaybackPolicyTest {
    @Test public void initialSessionNeverExceedsFifteenMinutes(){
        assertEquals(900000,PlaybackPolicy.remainingMillis(1000,1000));
        assertEquals(899000,PlaybackPolicy.remainingMillis(1000,1000001000L));
    }
    @Test public void expiresEvenIfDecoderHasCachedAudio(){
        assertEquals(0,PlaybackPolicy.remainingMillis(1000,1000+PlaybackPolicy.SESSION_NANOS));
        assertEquals(0,PlaybackPolicy.remainingMillis(1000,1000+PlaybackPolicy.SESSION_NANOS+1));
        assertEquals(0,PlaybackPolicy.remainingMillis(1000,999));
    }
    @Test public void repeatedPauseAndPlayAreIdempotent(){
        PlaybackPolicy.Intent action=new PlaybackPolicy.Intent();
        assertTrue(action.wantsPlay());action.pause();action.pause();assertFalse(action.wantsPlay());
        action.play();action.play();assertTrue(action.wantsPlay());
    }
    @Test public void preparationCanBePausedBeforeDecoderReady(){
        assertTrue(PlaybackPolicy.wantsPause("preparing"));
        assertTrue(PlaybackPolicy.wantsPause("playing"));
        assertFalse(PlaybackPolicy.wantsPause("paused"));
        PlaybackPolicy.Intent action=new PlaybackPolicy.Intent();action.pause();assertFalse(action.wantsPlay());
    }
}
