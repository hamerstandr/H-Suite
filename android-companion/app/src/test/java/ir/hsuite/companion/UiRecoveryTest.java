package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class UiRecoveryTest {
 @Test public void normalMountDoesNotInvokeFallback(){
   int[] calls={0};UiRecovery.render(()->calls[0]++,()->fail("Unexpected fallback"),e->fail("Unexpected error"));assertEquals(1,calls[0]);
 }
 @Test public void frameworkRuntimeExceptionSelectsSafeLayout(){
   int[] calls={0,0};UiRecovery.render(()->{throw new IllegalStateException("Window not attached");},()->calls[0]++,e->calls[1]++);assertArrayEquals(new int[]{1,1},calls);
 }
 @Test public void fallbackFailureIsNotMasked(){
   try{UiRecovery.render(()->{throw new IllegalStateException();},()->{throw new IllegalArgumentException();},e->{});fail();}catch(IllegalArgumentException expected){}
 }
}