package ir.hsuite.companion;
import org.junit.Test;
import static org.junit.Assert.*;
import java.io.*;
import java.net.*;
import javax.net.ssl.*;
public class UiSupportTest {
 @Test public void searchPersianEnglishAndNoResults(){
   assertTrue(SearchFilter.matches("کلیپ‌بورد و کنترل","كليپ"));
   assertTrue(SearchFilter.matches("گزارش H Suite.PDF","suite pdf"));
   assertTrue(SearchFilter.matches("رسانه و دانلود"," دانلود  رسانه "));
   assertTrue(SearchFilter.matches("عکس.jpg",""));
   assertFalse(SearchFilter.matches("عکس.jpg","فیلم"));
   assertFalse(SearchFilter.matches("کلیپ‌بورد","فایل شبکه"));
 }
 @Test public void safeErrorClassification(){
   assertEquals("security",ConnectionFailure.classify(new SSLHandshakeException("secret")));
   assertEquals("security",ConnectionFailure.classify(new IOException(new java.security.cert.CertificateException("secret"))));
   assertEquals("timeout",ConnectionFailure.classify(new SocketTimeoutException()));
   assertEquals("network",ConnectionFailure.classify(new ConnectException()));
   assertEquals("network",ConnectionFailure.classify(new IOException(new java.net.SocketException("reset"))));
   assertEquals("expired",ConnectionFailure.classify(new ConnectionFailure.Refused(401)));
   assertEquals("timeout",ConnectionFailure.classify(new ConnectionFailure.Refused(408)));
   assertEquals("timeout",ConnectionFailure.classify(new ConnectionFailure.Refused(504)));
   assertEquals("denied",ConnectionFailure.classify(new ConnectionFailure.Refused(403)));
   assertEquals("conflict",ConnectionFailure.classify(new ConnectionFailure.Refused(409)));
   assertEquals("other",ConnectionFailure.classify(new IOException("secret")));
 }
 @Test public void copyBounds()throws Exception{
   byte[] input={1,2,3};ByteArrayOutputStream out=new ByteArrayOutputStream();Session.copy(new ByteArrayInputStream(input),out,3,true);assertArrayEquals(input,out.toByteArray());
   try{Session.copy(new ByteArrayInputStream(input),out,2,false);fail();}catch(IOException expected){}
   try{Session.copy(new ByteArrayInputStream(input),out,4,true);fail();}catch(IOException expected){}
 }
}