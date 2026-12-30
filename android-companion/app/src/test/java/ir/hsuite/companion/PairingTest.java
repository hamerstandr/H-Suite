package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
public class PairingTest {
 String pin="A".repeat(64),code="B".repeat(48);
 String payload(String ip){return "HSUITE1|"+ip+"|17484|"+pin+"|"+code;}
 @Test public void privateOnly(){for(String ip:new String[]{"192.168.1.2","10.0.0.17","172.16.0.1","172.31.0.99"})assertTrue(Pairing.privateIp(ip));for(String ip:new String[]{"127.0.0.1","169.254.0.1","8.8.8.8","172.32.0.1","192.168.1.255","192.168.0.0","192.168.01.2","::1","192.168.1.2@public.example","192.168.1.256"})assertFalse(Pairing.privateIp(ip));}
 @Test public void qrStrict(){assertEquals("192.168.1.2",Pairing.parse(payload("192.168.1.2")).ip);for(String q:new String[]{payload("8.8.8.8"),payload("192.168.1.2").replace("17484","443"),payload("192.168.1.2")+"|",payload("192.168.1.2").replace(pin,"123"),"https://192.168.1.2"}){try{Pairing.parse(q);fail(q);}catch(IllegalArgumentException expected){}}}
 @Test public void actualCertificateChecks()throws Exception{
   java.util.Date time=java.util.Date.from(java.time.Instant.parse("2030-01-01T00:07:00Z"));
   java.security.cert.X509Certificate good=fixture("valid");
   pinned("192.168.3.2",good).verifyAt(good,time);
   reject(pinned("192.168.3.3",good),good,time);
   reject(Pairing.parse(payload("192.168.3.2")),good,time);
   reject(pinned("192.168.3.2",good),good,new java.util.Date(0));
   reject(pinned("192.168.3.2",good),good,java.util.Date.from(java.time.Instant.parse("2030-01-01T00:20:00Z")));
   for(String file:new String[]{"long-lived","client-only"}){java.security.cert.X509Certificate bad=fixture(file);reject(pinned("192.168.3.2",bad),bad,time);}
 }
 @Test public void reconnectPinStillRequiresCertificatePolicy()throws Exception{
   java.util.Date time=java.util.Date.from(java.time.Instant.parse("2030-01-01T00:07:00Z"));
   java.security.cert.X509Certificate good=fixture("valid");
   String keyPin=Pairing.hex(java.security.MessageDigest.getInstance("SHA-256").digest(good.getPublicKey().getEncoded()));
   Pairing trusted=Pairing.saved("192.168.3.2",keyPin);
   trusted.verifyAt(good,time);
   assertEquals(keyPin,trusted.observedKeyPin);
   reject(Pairing.saved("192.168.3.3",keyPin),good,time);
   reject(Pairing.saved("192.168.3.2",pin),good,time);
   reject(trusted,good,new java.util.Date(0));
   for(String file:new String[]{"long-lived","client-only"}){
     java.security.cert.X509Certificate bad=fixture(file);
     String ownPin=Pairing.hex(java.security.MessageDigest.getInstance("SHA-256").digest(bad.getPublicKey().getEncoded()));
     reject(Pairing.saved("192.168.3.2",ownPin),bad,time);
   }
   assertTrue(Pairing.allowedPath("/trusted-challenge"));
   assertFalse(Pairing.allowedPath("/trusted-challenge?host=public.example"));
   for(String ip:new String[]{"8.8.8.8","127.0.0.1","192.168.01.2"})try{Pairing.saved(ip,keyPin);fail(ip);}catch(IllegalArgumentException expected){}
 }
 @Test public void pathsAreRestricted()throws Exception{
   Pairing p=Pairing.parse(payload("192.168.1.2"));
   for(String path:new String[]{"//public.example/","/file/../status","/file/1?next=https://public.example","/control/7","/session#x","/admin"}){try{p.connect(path);fail(path);}catch(IllegalArgumentException expected){}}
 }
 private java.security.cert.X509Certificate fixture(String name)throws Exception{
   try(java.io.InputStream in=getClass().getResourceAsStream("/"+name+".der")){assertNotNull(in);return (java.security.cert.X509Certificate)java.security.cert.CertificateFactory.getInstance("X.509").generateCertificate(in);}
 }
 private Pairing pinned(String ip,java.security.cert.X509Certificate cert)throws Exception{return Pairing.parse("HSUITE1|"+ip+"|17484|"+Pairing.hex(java.security.MessageDigest.getInstance("SHA-256").digest(cert.getEncoded()))+"|"+code);}
 private void reject(Pairing p,java.security.cert.X509Certificate cert,java.util.Date time)throws Exception{try{p.verifyAt(cert,time);fail("Unexpected certificate acceptance");}catch(java.security.cert.CertificateException expected){}}
}