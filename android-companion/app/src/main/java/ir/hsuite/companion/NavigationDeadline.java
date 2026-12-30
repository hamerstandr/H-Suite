package ir.hsuite.companion;

/** Main-thread top-level navigation identity. A redirect shares its initiating deadline. */
final class NavigationDeadline {
    static final long TIMEOUT_MS=45_000;
    private long generation;
    private boolean running,started,stopped;
    private String expected;
    long begin(String url){generation++;expected=key(url);running=true;started=false;stopped=false;return generation;}
    private static String key(String value){try{java.net.URI u=java.net.URI.create(RemoteLink.navigation(value)).normalize();String path=u.getRawPath();return "https://"+u.getHost().toLowerCase(java.util.Locale.ROOT)+(path==null||path.isEmpty()?"/":path)+(u.getRawQuery()==null?"":"?"+u.getRawQuery());}catch(RuntimeException e){return null;}}
    static boolean sameDocument(String a,String b){String first=key(a),second=key(b);if(first==null||!first.equals(second))return false;try{return !java.util.Objects.equals(java.net.URI.create(a).getRawFragment(),java.net.URI.create(b).getRawFragment());}catch(RuntimeException e){return false;}}
    boolean running(){return running;}
    boolean started(){return started;}
    boolean stopped(){return stopped;}
    boolean matches(String url){return expected!=null&&expected.equals(key(url));}
    boolean redirect(String url){if(!running||url==null)return false;if(!matches(url))expected=key(url);return true;}
    boolean start(String url){if(!running||!matches(url))return false;started=true;return true;}
    boolean finish(String url){if(!running||!started||!matches(url))return false;cancel(false);return true;}
    boolean fail(String url){if(!running||!matches(url))return false;cancel(true);return true;}
    boolean expires(long ticket){if(!running||ticket!=generation)return false;cancel(true);return true;}
    void cancel(boolean stopped){generation++;running=false;started=false;this.stopped=stopped;}
}
