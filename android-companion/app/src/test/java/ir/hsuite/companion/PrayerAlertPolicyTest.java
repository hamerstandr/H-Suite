package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class PrayerAlertPolicyTest {
 @Test public void usesAlarmVolumeWithoutOverridingDevicePolicy(){
   assertEquals("",PrayerAlertPolicy.blockReason(true,true,3,false));
   assertFalse(PrayerAlertPolicy.blockReason(true,true,0,false).isEmpty());
   assertFalse(PrayerAlertPolicy.blockReason(false,true,3,false).isEmpty());
   assertFalse(PrayerAlertPolicy.blockReason(true,false,3,false).isEmpty());
   assertFalse(PrayerAlertPolicy.blockReason(true,true,3,true).isEmpty());
 }
 @Test public void fullScreenRespectsEveryGate(){
   for(int n=0;n<16;n++){
     boolean p=(n&1)!=0,o=(n&2)!=0,a=(n&4)!=0,f=(n&8)!=0;
     assertEquals(n==7,PrayerAlertPolicy.showFullScreen(p,o,a,f));
   }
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
