package ir.hsuite.companion;
import java.io.*;
import java.lang.reflect.*;
import javax.net.ssl.*;
/** Opt-in localhost integration probe, run against Windows Smoke test server only. */
public class InteropProbe {
 public static void main(String[] args)throws Exception{
   if(args.length!=2||!args[0].matches("[0-9A-F]{64}")||!args[1].equals("A".repeat(48)))throw new IllegalArgumentException("Expected synthetic fixture");
   Constructor<Pairing> constructor=Pairing.class.getDeclaredConstructor(String.class,String.class,String.class);
   constructor.setAccessible(true); // sole test-only loopback override; production parser rejects loopback.
   Pairing p=constructor.newInstance("127.0.0.1",args[0],args[1]);
   Pairing bad=constructor.newInstance("127.0.0.1","0".repeat(64),args[1]);
   HttpsURLConnection refused=bad.connect("/status");try{refused.getResponseCode();throw new AssertionError("Wrong pinned certificate accepted");}catch(SSLHandshakeException expected){}finally{refused.disconnect();}
   HttpsURLConnection noCookie=p.connect("/status");try{expect(noCookie,403);}finally{noCookie.disconnect();}
   HttpsURLConnection pair=post(p,"/pair",true,null);
   String cookie;
   try{expect(pair,200);cookie=pair.getHeaderField("Set-Cookie").split(";")[0];if(!cookie.matches("h_dashboard=[0-9A-F]{48}"))throw new AssertionError("Cookie");if(!pair.getHeaderField("Set-Cookie").toLowerCase().contains("secure"))throw new AssertionError("Secure");}finally{pair.disconnect();}
   HttpsURLConnection replay=post(p,"/pair",true,cookie);try{expect(replay,401);}finally{replay.disconnect();}
   HttpsURLConnection status=p.connect("/status");status.setRequestProperty("Cookie",cookie);try{expect(status,200);try(InputStream in=status.getInputStream()){if(!new String(in.readAllBytes(),java.nio.charset.StandardCharsets.UTF_8).equals("synthetic"))throw new AssertionError("Body");}}finally{status.disconnect();}
   System.out.println("Java/Windows native TLS pin, session cookie, replay and status passed");
 }
 static HttpsURLConnection post(Pairing p,String path,boolean pair,String cookie)throws Exception{
   HttpsURLConnection c=p.connect(path);c.setRequestMethod("POST");c.setDoOutput(true);c.setFixedLengthStreamingMode(0);c.setRequestProperty("X-HSuite","1");
   if(pair)c.setRequestProperty("X-Code",p.code);if(cookie!=null)c.setRequestProperty("Cookie",cookie);
   try(OutputStream out=c.getOutputStream()){}return c;
 }
 static void expect(HttpsURLConnection c,int code)throws Exception{if(c.getResponseCode()!=code)throw new AssertionError("Expected HTTP "+code+" got "+c.getResponseCode());}
}