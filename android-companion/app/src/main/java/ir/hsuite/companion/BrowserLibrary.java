package ir.hsuite.companion;

import java.net.URI;
import java.util.ArrayList;
import java.util.List;

/** Small local-only collections; never serialize query/fragment or unvalidated URLs. */
final class BrowserLibrary {
    static final int MAX_HISTORY=40,MAX_BOOKMARKS=24,MAX_TABS=3;
    private BrowserLibrary(){}
    static String safeUrl(String value){
        try{
            URI u=URI.create(RemoteLink.navigation(value));
            if(u.getRawQuery()!=null||u.getRawFragment()!=null)return null;
            return u.toASCIIString();
        }catch(RuntimeException e){return null;}
    }
    static String origin(String value){
        try{URI u=URI.create(RemoteLink.navigation(value));return "https://"+u.getRawAuthority()+"/";}
        catch(RuntimeException e){return null;}
    }
    static List<String> read(String raw,int max){
        ArrayList<String> list=new ArrayList<>();if(raw==null||raw.length()>max*(RemoteLink.MAX_URL+1))return list;
        for(String line:raw.split("\\n",-1)){String safe=safeUrl(line);if(safe!=null&&!list.contains(safe)){list.add(safe);if(list.size()==max)break;}}
        return list;
    }
    static List<String> prepend(List<String> old,String value,int max){
        ArrayList<String> out=new ArrayList<>();String safe=safeUrl(value);
        if(safe!=null)out.add(safe);
        for(String entry:old){String url=safeUrl(entry);if(url!=null&&!out.contains(url)&&out.size()<max)out.add(url);}
        return out;
    }
    static String write(List<String> values,int max){return String.join("\n",read(String.join("\n",values),max));}
    static String label(String uri){try{URI url=URI.create(uri);String path=url.getRawPath();if(path==null||path.equals("/"))path="";return url.getHost()+path;}catch(RuntimeException e){return "";}}
}
