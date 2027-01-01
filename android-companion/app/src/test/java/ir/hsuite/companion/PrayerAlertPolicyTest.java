package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class PrayerAlertPolicyTest {
 @Test public void independentAlarmVolumeAndMedia(){
   // Ringer mode intentionally is not an input: silent/vibrate cannot block a permitted alarm.
   assertEquals("",PrayerAlertPolicy.blockReason(false,3,false,false));
   assertFalse(PrayerAlertPolicy.blockReason(false,0,false,false).isEmpty());
   assertFalse(PrayerAlertPolicy.blockReason(true,3,false,false).isEmpty());
   assertFalse(PrayerAlertPolicy.blockReason(false,3,true,false).isEmpty());
   assertFalse(PrayerAlertPolicy.blockReason(false,3,false,true).isEmpty());
 }
 @Test public void dndAllowsAlarmsWhenConfiguredAndDoesNotOverrideRestrictions(){
   assertFalse(PrayerAlertPolicy.dndBlocksAlarm(PrayerAlertPolicy.DndMode.NORMAL,null));
   assertFalse(PrayerAlertPolicy.dndBlocksAlarm(PrayerAlertPolicy.DndMode.ALARMS_ONLY,null));
   assertFalse(PrayerAlertPolicy.dndBlocksAlarm(PrayerAlertPolicy.DndMode.PRIORITY,true));
   assertTrue(PrayerAlertPolicy.dndBlocksAlarm(PrayerAlertPolicy.DndMode.PRIORITY,false));
   assertTrue(PrayerAlertPolicy.dndBlocksAlarm(PrayerAlertPolicy.DndMode.TOTAL_SILENCE,null));
   assertFalse(PrayerAlertPolicy.dndBlocksAlarm(PrayerAlertPolicy.DndMode.PRIORITY,null)); // actual OS still enforces audio routing
 }
 @Test public void playbackVolumeIsLocalAndBounded(){
   assertEquals(0,PrayerAlertPolicy.volumePercent(-20));assertEquals(100,PrayerAlertPolicy.volumePercent(140));
   assertEquals(0f,PrayerAlertPolicy.volumeGain(0),0.001f);assertEquals(0.35f,PrayerAlertPolicy.volumeGain(35),0.001f);assertEquals(1f,PrayerAlertPolicy.volumeGain(100),0.001f);
 }
 @Test public void fullScreenRespectsEveryGate(){
   for(int n=0;n<16;n++){
     boolean p=(n&1)!=0,o=(n&2)!=0,a=(n&4)!=0,f=(n&8)!=0;
     assertEquals(n==7,PrayerAlertPolicy.showFullScreen(p,o,a,f));
   }
 }
 @Test public void changingSoundPreservesOnlyPriorExplicitOptIn(){
   assertTrue(PrayerSound.retainPlayback(true,2,""));
   assertTrue(PrayerSound.retainPlayback(true,PrayerSound.LOCAL,"content://fixture/audio"));
   assertFalse(PrayerSound.retainPlayback(false,2,""));
   assertFalse(PrayerSound.retainPlayback(true,PrayerSound.SYSTEM,""));
   assertFalse(PrayerSound.retainPlayback(true,PrayerSound.LOCAL,""));
 }
 @Test public void firstScreenIsIndependentOfAudioFailureAndRetryCannotWakeAgain(){
   assertTrue(PrayerAlertPolicy.showFullScreen(true,true,true,false));
   assertFalse(PrayerAlertPolicy.showFullScreen(true,true,true,true));
 }
 @Test public void staleOrEarlyNotificationsNeverWakeScreen(){
   long t=9000000;
   assertFalse(PrayerAlertPolicy.timely(0,t));
   assertFalse(PrayerAlertPolicy.timely(t,t-30001));
   assertTrue(PrayerAlertPolicy.timely(t,t-30000));
   assertTrue(PrayerAlertPolicy.timely(t,t));
   assertTrue(PrayerAlertPolicy.timely(t,t+900000));
   assertFalse(PrayerAlertPolicy.timely(t,t+900001));
 }
}
