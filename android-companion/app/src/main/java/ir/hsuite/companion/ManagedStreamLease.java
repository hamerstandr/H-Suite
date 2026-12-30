package ir.hsuite.companion;
import org.json.JSONObject;
/** A short-lived, opaque server-issued grant for one approved item, held only in memory. */
final class ManagedStreamLease {
    final int id; final String token,name,mime; final boolean video; final long size;
    ManagedStreamLease(RemoteDownloadItem item,String raw) throws Exception {
        if(item==null||!item.canStream())throw new IllegalArgumentException("Unavailable media");
        JSONObject response=new JSONObject(raw);String t=response.getString("token"),type=response.getString("mime");
        Object length=response.get("size");if(!validToken(t)||!(length instanceof Integer||length instanceof Long)||((Number)length).longValue()!=item.size)throw new IllegalArgumentException("Invalid grant");
        boolean v=item.isVideo();if(!type.matches(v?"video/(mp4|webm|3gpp|quicktime|x-m4v)":"audio/(mpeg|mp3|wav|x-wav|flac|ogg|mp4|aac|x-m4a|m4a|x-flac|x-aac)"))throw new IllegalArgumentException("Unexpected media format");
        id=item.id;token=t;name=item.name;video=v;mime=type;size=item.size;
    }
    static boolean validToken(String token){return token!=null&&token.matches("[A-F0-9]{48}");}
    String path(){return "/download-center/"+id+"/stream/"+token;}
}
