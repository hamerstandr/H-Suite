package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class SessionHealthTest {
 @Test public void backFromToolThenDashboardKeepsSameInvitation(){
   assertEquals(SessionHealth.Back.DASHBOARD,SessionHealth.back(true,false,false));
   for(int i=0;i<20;i++)assertEquals(SessionHealth.Back.BACKGROUND,SessionHealth.back(true,true,false));
 }
 @Test public void noSessionCanFinish(){assertEquals(SessionHealth.Back.FINISH,SessionHealth.back(false,true,false));}
 @Test public void playbackKeepsTask(){assertEquals(SessionHealth.Back.BACKGROUND,SessionHealth.back(true,true,true));}
 @Test public void revokedNeverLooksConnected(){for(int status:new int[]{401,403})assertEquals(SessionHealth.Result.ENDED,SessionHealth.http(status));}
 @Test public void connectionBadgeMustNeverClaimConnectedBeforeLiveConfirmation(){
   assertTrue(SessionHealth.connected(SessionHealth.Result.OK));
   for(SessionHealth.Result result:new SessionHealth.Result[]{SessionHealth.Result.UNREACHABLE,SessionHealth.Result.ENDED,SessionHealth.Result.SECURITY})assertFalse(SessionHealth.connected(result));
 }
 @Test public void transientErrorsCanRecover(){for(int status:new int[]{404,409,429,500,503})assertEquals(SessionHealth.Result.UNREACHABLE,SessionHealth.http(status));assertEquals(SessionHealth.Result.OK,SessionHealth.http(200));}
}
