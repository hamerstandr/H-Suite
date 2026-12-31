package ir.hsuite.companion;
import java.net.*;
import java.io.*;
import javax.net.ssl.*;
final class ConnectionFailure {
 static final class Refused extends IOException {final int status;Refused(int s){super("Request refused");status=s;}}
 static String classify(Throwable e){
  for(Throwable t=e;t!=null;t=t.getCause()){
   if(t instanceof SSLException || t instanceof java.security.cert.CertificateException)return "security";
   if(t instanceof Refused){int s=((Refused)t).status;if(s==401)return "expired";if(s==408||s==504)return "timeout";if(s==403)return "denied";if(s==409||s==404)return "conflict";return "other";}
   if(t instanceof SocketTimeoutException)return "timeout";
   if(t instanceof SocketException||t instanceof UnknownHostException||t instanceof NoRouteToHostException)return "network";
  }return "other";
 }
}