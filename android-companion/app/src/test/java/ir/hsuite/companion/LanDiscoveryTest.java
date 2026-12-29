package ir.hsuite.companion;
import org.junit.Test;
import java.net.InetAddress;
import static org.junit.Assert.*;
public class LanDiscoveryTest {
 @Test public void nearbyRequiresSourceAndCertificate() throws Exception{
   InetAddress source=InetAddress.getByName("192.168.1.2");
   String pin="A".repeat(64);
   String reply="HSUITE_FOUND_2|192.168.1.2|17484|"+pin;
   assertEquals(pin,LanDiscovery.parseHost(reply,source).pin);
   assertNull(LanDiscovery.parseHost(reply+"0",source));
   assertNull(LanDiscovery.parseHost(reply,InetAddress.getByName("192.168.1.3")));
   assertEquals("9503-872A-559B",Pairing.comparison(pin,"B".repeat(48)));
 }
 @Test public void manualAndQrShareValidation(){
   String pin="A".repeat(64),code="F".repeat(48);
   Pairing p=Pairing.parse(Pairing.manualPayload(" 192.168.1.2 ","17484",pin,code));
   assertEquals("192.168.1.2",p.ip);assertEquals(pin,p.pin);assertEquals(code,p.code);
 }
 @Test(expected=IllegalArgumentException.class) public void arbitraryPortDenied(){
   Pairing.manualPayload("192.168.1.2","443","A".repeat(64),"F".repeat(48));
 }
 @Test(expected=IllegalArgumentException.class) public void publicAddressDenied(){
   Pairing.manualPayload("8.8.8.8","17484","A".repeat(64),"F".repeat(48));
 }
 @Test public void discoveryDoesNotAcceptSpoofedOrUnexpectedPayload() throws Exception{
   InetAddress host=InetAddress.getByName("192.168.1.2");
   assertEquals("192.168.1.2",LanDiscovery.parse("HSUITE_FOUND_1|192.168.1.2|17484",host));
   assertNull(LanDiscovery.parse("HSUITE_FOUND_1|192.168.1.3|17484",host));
   assertNull(LanDiscovery.parse("HSUITE_FOUND_1|192.168.1.2|443",host));
   assertNull(LanDiscovery.parse("HSUITE_FOUND_1|192.168.1.2|17484|secret",host));
   assertNull(LanDiscovery.parse("HSUITE_FOUND_1|8.8.8.8|17484",InetAddress.getByName("8.8.8.8")));
 }
}