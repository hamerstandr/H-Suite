package ir.hsuite.companion;
import java.net.*;
import java.security.*;
import java.security.cert.*;
import java.util.*;
import javax.net.ssl.*;
final class Pairing {
 final String ip, pin, code;
 final boolean trusted;
 volatile String observedKeyPin;
 private Pairing(String ip,String pin,String code){this(ip,pin,code,false);}
 private Pairing(String ip,String pin,String code,boolean trusted){this.ip=ip;this.pin=pin;this.code=code;this.trusted=trusted;}
 static Pairing saved(String ip,String keyPin){if(!privateIp(ip)||!keyPin.matches("[0-9A-F]{64}"))throw new IllegalArgumentException("Invalid trusted host");return new Pairing(ip,keyPin,null,true);}
 static Pairing nearby(String ip,String pin){
   if(!privateIp(ip)||!pin.matches("[0-9A-F]{64}"))throw new IllegalArgumentException("Invalid host");
   return new Pairing(ip,pin,null);
 }
 static String comparison(String pin,String nonce) throws GeneralSecurityException {
   byte[] input=(pin+nonce).getBytes(java.nio.charset.StandardCharsets.US_ASCII);
   String digest=hex(MessageDigest.getInstance("SHA-256").digest(input));
   return digest.substring(0,4)+"-"+digest.substring(4,8)+"-"+digest.substring(8,12);
 }
 static Pairing parse(String text) {
   String[] p=text.trim().split("\\|",-1);
   if(p.length!=5 || !p[0].equals("HSUITE1") || !p[2].equals("17484") ||
      !privateIp(p[1]) || !p[3].matches("[0-9A-Fa-f]{64}") || !p[4].matches("[0-9A-Fa-f]{48}")) throw new IllegalArgumentException("Invalid QR");
   return new Pairing(p[1],p[3].toUpperCase(Locale.ROOT),p[4]);
 }
 static String manualPayload(String ip,String port,String pin,String code){
   String result="HSUITE1|"+ip.trim()+"|"+port.trim()+"|"+pin.trim().replace(":","")+"|"+code.trim();
   parse(result);return result;
 }
 static boolean privateIp(String ip){
   String[] p=ip.split("\\.",-1);if(p.length!=4)return false;
   int[] b=new int[4];
   for(int i=0;i<4;i++){if(!p[i].matches("0|[1-9][0-9]{0,2}"))return false;b[i]=Integer.parseInt(p[i]);if(b[i]>255)return false;}
   return b[3]>0 && b[3]<255 && (b[0]==10 || b[0]==192&&b[1]==168 || b[0]==172&&b[1]>=16&&b[1]<=31);
 }
 static String hex(byte[] data){StringBuilder b=new StringBuilder();for(byte v:data)b.append(String.format(Locale.ROOT,"%02X",v&255));return b.toString();}
 void verify(X509Certificate certificate) throws CertificateException {verifyAt(certificate,new Date());}
 void verifyAt(X509Certificate certificate,Date time) throws CertificateException {
   try {
     certificate.checkValidity(time);
     if(!MessageDigest.isEqual(pin.getBytes(java.nio.charset.StandardCharsets.US_ASCII),
       hex(MessageDigest.getInstance("SHA-256").digest(trusted?certificate.getPublicKey().getEncoded():certificate.getEncoded())).getBytes(java.nio.charset.StandardCharsets.US_ASCII)))throw new CertificateException("Certificate mismatch");
     boolean san=false;
     Collection<List<?>> names=certificate.getSubjectAlternativeNames();
     if(names!=null)for(List<?> n:names)if(n.size()==2 && Integer.valueOf(7).equals(n.get(0)) && ip.equals(n.get(1)))san=true;
     if(!san || certificate.getBasicConstraints()>=0 || certificate.getNotAfter().getTime()-certificate.getNotBefore().getTime()>17*60*1000L)throw new CertificateException("Incorrect IP or lifetime");
     java.util.List<String> usage=certificate.getExtendedKeyUsage();
     if(usage==null || !usage.contains("1.3.6.1.5.5.7.3.1")) throw new CertificateException("Not a server certificate");
     certificate.verify(certificate.getPublicKey());
     observedKeyPin=hex(MessageDigest.getInstance("SHA-256").digest(certificate.getPublicKey().getEncoded()));
   }catch(GeneralSecurityException e){throw new CertificateException("Pairing certificate rejected",e);}
 }
 SSLSocketFactory factory() throws GeneralSecurityException {
   X509TrustManager trust=new X509TrustManager(){
     public void checkClientTrusted(X509Certificate[] c,String a)throws CertificateException{throw new CertificateException("Clients not trusted");}
     public void checkServerTrusted(X509Certificate[] c,String a)throws CertificateException{if(c==null||c.length!=1)throw new CertificateException("Expected one certificate");verify(c[0]);}
     public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}
   };
   SSLContext context=SSLContext.getInstance("TLS");context.init(null,new TrustManager[]{trust},new SecureRandom());return context.getSocketFactory();
 }
 static boolean allowedPath(String path){return path!=null&&path.matches("/(?:pair|trusted-challenge|session|status|file/[0-9]+|upload|clip/(?:read|write)|control/[1-6]|audio(?:/[0-9]+)?|downloads|download/[0-9]+|download-center(?:/enqueue|/[0-9]+/(?:file|remove|delete|pause|resume|rename|stream(?:/[A-F0-9]{48})?))?)");}
 HttpsURLConnection connect(String path) throws Exception {
   if(!allowedPath(path))throw new IllegalArgumentException("Invalid request");
   HttpsURLConnection c=(HttpsURLConnection)new URL("https",ip,17484,path).openConnection(Proxy.NO_PROXY);
   c.setSSLSocketFactory(factory());
   c.setHostnameVerifier((host,session)->{
     if(!ip.equals(host))return false;
     try {java.security.cert.Certificate[] chain=session.getPeerCertificates();if(chain.length!=1)return false;verify((X509Certificate)chain[0]);return true;}catch(Exception e){return false;}
   });
   c.setInstanceFollowRedirects(false);c.setConnectTimeout(5000);c.setReadTimeout(60000);c.setUseCaches(false);
   return c;
 }
}
