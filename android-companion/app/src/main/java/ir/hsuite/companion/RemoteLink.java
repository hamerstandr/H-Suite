package ir.hsuite.companion;

import java.net.URI;
import java.net.IDN;
import java.net.URLEncoder;
import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** Only normal, public HTTP(S) links. DNS is independently validated by Windows before fetching. */
final class RemoteLink {
    static final int MAX_URL=2048,MAX_TEXT=8192;
    private static final Pattern URL=Pattern.compile("(?i)https?://[^\\s<>\"'\\u0000-\\u001f]+");
    private RemoteLink(){}
    private static URI validated(String value){
        if(value==null||value.length()>MAX_URL||!value.equals(value.trim())||value.matches("(?s).*[\\p{Cntrl}\\u202a-\\u202e\\u2066-\\u2069\\\\].*"))throw new IllegalArgumentException("Invalid URL");
        URI u=URI.create(value);String scheme=u.getScheme(),host=u.getHost();
        if(scheme==null||(!scheme.equalsIgnoreCase("http")&&!scheme.equalsIgnoreCase("https"))||host==null||u.getRawUserInfo()!=null)throw new IllegalArgumentException("Unsupported URL");
        String h=IDN.toASCII(host.toLowerCase(Locale.ROOT));
        if(!h.contains(".")||h.endsWith(".")||h.contains(":")||h.matches("[0-9.]+")||h.endsWith(".local")||h.endsWith(".localhost")||h.endsWith(".internal")||h.endsWith(".home")||h.endsWith(".home.arpa")||h.endsWith(".test")||h.endsWith(".invalid"))throw new IllegalArgumentException("Public host required");
        int port=u.getPort();if(port!=-1&&port!=(scheme.equalsIgnoreCase("https")?443:80))throw new IllegalArgumentException("Nonstandard port");
        return u;
    }
    static String direct(String value){
        URI u=validated(value);String q=u.getRawQuery(),host=u.getHost().toLowerCase(Locale.ROOT);
        if(host.equals("dl-siloo.telewebion.ir"))throw new IllegalArgumentException("Temporary delivery URL not supported");
        if(u.getRawFragment()!=null||q!=null&&!officialPublicMetadata(u))throw new IllegalArgumentException("Parameterized or private URL not allowed");
        for(String domain:new String[]{"youtube.com","youtu.be","youtube-nocookie.com","googlevideo.com","ytimg.com","youtube.googleapis.com","youtubei.googleapis.com"})
            if(host.equals(domain)||host.endsWith("."+domain))throw new IllegalArgumentException("Protected media not supported");
        if(u.getPath().toLowerCase(Locale.ROOT).matches(".*\\.(m3u8|mpd|m3u)$"))throw new IllegalArgumentException("Media manifests not supported");
        return u.toASCIIString();
    }
    // These four public fields are from the visible download link, not an
    // authorization token. Preserve only the exact coherent first-party form.
    // Compare the raw spelling to the known encoded referrer: no decoding of
    // arbitrary data, encoded keys, double encoding, or extra parameters.
    private static boolean officialPublicMetadata(URI u){
        if(!"https".equals(u.getScheme())||!"dl.telewebion.ir".equals(u.getRawAuthority())||
            u.getRawFragment()!=null||u.getRawQuery()==null)return false;
        Matcher file=Pattern.compile("^/[a-fA-F0-9]{8}-(?:[a-fA-F0-9]{4}-){3}[a-fA-F0-9]{12}/(0x[a-fA-F0-9]+)/([0-9]{3,4}p)/$").matcher(u.getRawPath());
        if(!file.matches())return false;
        String episode=file.group(1),quality=file.group(2);
        java.util.Map<String,String> required=new java.util.HashMap<>();
        required.put("coid",episode);required.put("ql",quality);
        required.put("dl","telewebion.ir%2Fepisode%2F"+episode);required.put("up","home");
        for(String part:u.getRawQuery().split("&",-1)){
            int i=part.indexOf('=');
            if(i<=0)return false;
            String expected=required.remove(part.substring(0,i));
            if(expected==null||!expected.equals(part.substring(i+1)))return false;
        }
        return required.isEmpty();
    }
    // This is an explicit top-level link selection, not hidden player discovery.
    // Restrict early interception to common file extensions, or the established
    // official Telewebion download route (only exact public metadata; no credentials).
    static boolean explicitDownloadTarget(String value){
        try{
            URI u=URI.create(direct(value));String path=u.getPath().toLowerCase(Locale.ROOT);
            boolean episode=u.getHost().equalsIgnoreCase("dl.telewebion.ir")&&
                path.matches("^/[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}/0x[a-f0-9]+/[0-9]{3,4}p/$");
            return episode||path.matches(".*\\.(mp4|webm|mkv|mp3|wav|ogg|m4a|flac|zip|rar|7z|gz|tar|apk|iso|msi|exe|pdf|epub|docx|xlsx|pptx)$");
        }catch(IllegalArgumentException e){return false;}
    }
    // Only a user-selected official episode download link may drop known tracking
    // parameters. No generic URL sanitization, player discovery, credentials,
    // signed query, or downstream CDN link is accepted by this exception.
    static String officialEpisodePage(String page){
        try{
            URI u=validated(page);
            return "https".equalsIgnoreCase(u.getScheme())&&"telewebion.ir".equalsIgnoreCase(u.getHost())&&u.getPort()==-1&&
                u.getRawPath().matches("^/episode/0x[a-fA-F0-9]+/?$")?"https://telewebion.ir"+u.getRawPath():null;
        }catch(IllegalArgumentException e){return null;}
    }
    static String officialEpisodeDownload(String page,String candidate){
        try{
            URI source=validated(page),target=validated(candidate);
            if(!"https".equalsIgnoreCase(source.getScheme())||!"https".equalsIgnoreCase(target.getScheme())||
                !"telewebion.ir".equalsIgnoreCase(source.getHost())||!"dl.telewebion.ir".equalsIgnoreCase(target.getHost())||
                source.getPort()!=-1||target.getPort()!=-1||target.getRawFragment()!=null)return null;
            Matcher episode=Pattern.compile("^/episode/(0x[a-fA-F0-9]+)/?$").matcher(source.getRawPath());
            Matcher file=Pattern.compile("^/[a-fA-F0-9]{8}-(?:[a-fA-F0-9]{4}-){3}[a-fA-F0-9]{12}/(0x[a-fA-F0-9]+)/[0-9]{3,4}p/$").matcher(target.getRawPath());
            if(!episode.matches()||!file.matches()||!episode.group(1).equalsIgnoreCase(file.group(1)))return null;
            if(officialPublicMetadata(target))return direct(candidate);
            String query=target.getRawQuery();
            if(query!=null){
                java.util.Set<String> keys=new java.util.HashSet<>();
                for(String parameter:query.split("&",-1)){
                    int separator=parameter.indexOf('=');
                    if(separator<=0)return null;
                    String key=parameter.substring(0,separator);
                    if(!key.matches("utm_(source|medium|campaign|content|term|id|source_platform|creative_format|marketing_tactic)")||
                        !keys.add(key))return null;
                    // Reject separator ambiguity, encoded controls and any
                    // unrecognized encoding; query values are never forwarded.
                    String value=parameter.substring(separator+1);
                    if(!value.matches("(?:[A-Za-z0-9._~+\\-]|%[0-9A-Fa-f]{2})*")||
                        Pattern.compile("(?i)%(?:[01][0-9a-f]|7f|26|3b|3d|25|5c)").matcher(value).find())return null;
                }
            }
            return direct("https://dl.telewebion.ir"+target.getRawPath());
        }catch(IllegalArgumentException e){return null;}
    }
    // Only an explicit long press (or the existing manual download button)
    // should turn a common text document link into a download.
    static boolean explicitTextTarget(String value){
        try{return URI.create(direct(value)).getRawPath().toLowerCase(Locale.ROOT).endsWith(".txt");}
        catch(IllegalArgumentException e){return false;}
    }
    static boolean playbackPage(String value){
        try{
            URI u=validated(value);String host=u.getHost().toLowerCase(Locale.ROOT),path=u.getPath();
            return (host.equals("namasha.com")||host.equals("www.namasha.com"))&&path.startsWith("/v/")||
                (host.equals("telewebion.ir")||host.equals("www.telewebion.ir"))&&path.startsWith("/episode/");
        }catch(IllegalArgumentException e){return false;}
    }
    static String navigation(String value){
        URI u=validated(value);if(!u.getScheme().equalsIgnoreCase("https"))throw new IllegalArgumentException("HTTPS required");
        return u.toASCIIString();
    }
    static String address(String value){
        String v=value==null?"":value.trim();if(v.isEmpty()||v.length()>MAX_URL)throw new IllegalArgumentException("Invalid address");
        if(v.matches("(?i)^[a-z][a-z0-9+.-]*:.*"))return navigation(v);
        if(v.contains(".")&&!v.matches(".*\\s.*"))return navigation("https://"+v);
        try{return "https://www.google.com/search?q="+URLEncoder.encode(v,"UTF-8");}catch(java.io.UnsupportedEncodingException impossible){throw new AssertionError(impossible);}
    }
    static String singleSharedUrl(String text){
        if(text==null||text.length()>MAX_TEXT)return null;
        Matcher m=URL.matcher(text);if(!m.find())return null;String candidate=m.group();
        if(m.find())return null;
        try{return direct(candidate);}catch(IllegalArgumentException e){return null;}
    }
    static boolean validSharedText(String value){return value!=null&&!value.trim().isEmpty()&&value.length()<=MAX_TEXT;}
}
