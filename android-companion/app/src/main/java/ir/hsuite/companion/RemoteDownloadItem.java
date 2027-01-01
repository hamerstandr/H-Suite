package ir.hsuite.companion;

import java.util.Locale;
import java.text.NumberFormat;

/** Metadata only. File names never become URL paths; the integer ID identifies the desktop snapshot. */
final class RemoteDownloadItem {
    static final int MAX_ROWS=48,MAX_CENTER_ROWS=80,MAX_NAME=180;
    final int id;
    final String name,state;
    final long size,received;
    final boolean center,receiveAllowed,streamAllowed,removeAllowed,deleteAllowed,pauseAllowed,resumeAllowed,renameAllowed;
    RemoteDownloadItem(Object id,Object name,Object size,Object state){this(id,name,size,state,0L,false,false,false,false,false);}
    RemoteDownloadItem(Object id,Object name,Object size,Object state,Object received,boolean center,boolean canReceive,boolean canStream,boolean canRemove,boolean canDelete){this(id,name,size,state,received,center,canReceive,canStream,canRemove,canDelete,false,false);}
    RemoteDownloadItem(Object id,Object name,Object size,Object state,Object received,boolean center,boolean canReceive,boolean canStream,boolean canRemove,boolean canDelete,boolean canPause,boolean canResume){this(id,name,size,state,received,center,canReceive,canStream,canRemove,canDelete,canPause,canResume,false);}
    RemoteDownloadItem(Object id,Object name,Object size,Object state,Object received,boolean center,boolean canReceive,boolean canStream,boolean canRemove,boolean canDelete,boolean canPause,boolean canResume,boolean canRename){
        this.id=(int)wholeNumber(id,Integer.MAX_VALUE,"Invalid id");
        this.size=wholeNumber(size,Long.MAX_VALUE,"Invalid size");
        this.received=wholeNumber(received,Long.MAX_VALUE,"Invalid progress");
        if(this.size>0&&this.received>this.size)throw new IllegalArgumentException("Invalid received bytes");
        this.center=center;receiveAllowed=canReceive;streamAllowed=canStream;removeAllowed=canRemove;deleteAllowed=canDelete;pauseAllowed=canPause;resumeAllowed=canResume;renameAllowed=canRename;
        if(!(name instanceof String)||((String)name).length()>MAX_NAME)throw new IllegalArgumentException("Invalid filename");
        this.name=safeName((String)name,"فایل");
        if(!(state instanceof String)||!((String)state).matches("completed|downloading|queued|pending|paused|failed|cancelled|stopped|missing"))throw new IllegalArgumentException("Invalid download state");
        this.state=(String)state;
    }
    private static long wholeNumber(Object o,long max,String error){
        // A JSON fractional number, infinity, numeric string or boolean is never an ID/size.
        if(!(o instanceof Integer||o instanceof Long||o instanceof Short||o instanceof Byte))throw new IllegalArgumentException(error);
        long value=((Number)o).longValue();
        if(value<0||value>max)throw new IllegalArgumentException(error);
        return value;
    }
    boolean canReceive(){return state.equals("completed")&&size>0&&size<=Session.LIMIT&&(!center||receiveAllowed);}
    boolean canStream(){return center&&streamAllowed&&state.equals("completed")&&size>0&&size<=Session.LIMIT&&(isAudio()||isVideo());}
    boolean canRemove(){return center&&removeAllowed;}
    boolean canDelete(){return center&&deleteAllowed;}
    boolean canRename(){return center&&renameAllowed&&state.equals("completed");}
    boolean canPause(){return center&&pauseAllowed&&(state.equals("pending")||state.equals("downloading"));}
    boolean canResume(){return center&&resumeAllowed&&(state.equals("paused")||state.equals("stopped"));}
    boolean isVideo(){return name.toLowerCase(Locale.ROOT).matches(".*\\.(mp4|m4v|webm|3gp|mov)$");}
    boolean isAudio(){return name.toLowerCase(Locale.ROOT).matches(".*\\.(mp3|wav|flac|ogg|m4a|m4b|aac|oga)$");}
    int progress(){return state.equals("completed")?100:size<=0?-1:(int)Math.min(100,100.0*received/size);}
    String receivedLabel(){return bytesLabel(received);}
    static String safeName(String value,String fallback){
        if(value==null)return fallback;
        // Keep ordinary Persian (including ZWNJ), strip control and bidi override/isolates.
        String result=value.replaceAll("[\\p{Cntrl}/\\\\\\u202A-\\u202E\\u2066-\\u2069]","_").trim();
        if(result.length()>MAX_NAME)result=result.substring(0,MAX_NAME);
        return result.isEmpty()||result.equals(".")||result.equals("..")?fallback:result;
    }
    String stateLabel(){return switch(state){
        case "completed"->canReceive()?"کامل":"کامل، خارج از محدودهٔ انتقال";
        case "downloading"->"در حال دانلود";
        case "queued","pending"->"در صف";
        case "paused"->"متوقف";
        case "failed"->"ناموفق";
        case "cancelled","stopped"->"لغوشده";
        case "missing"->"فایل روی رایانه موجود نیست";
        default->"نامشخص";
    };}
    String sizeLabel(){return size==0?"حجم نامشخص":bytesLabel(size);}
    private static String bytesLabel(long size){
        NumberFormat f=NumberFormat.getNumberInstance(Locale.forLanguageTag("fa-IR"));f.setMaximumFractionDigits(1);
        if(size>=1024L*1024*1024)return f.format(size/(1024d*1024*1024))+" گیگابایت";
        if(size>=1024L*1024)return f.format(size/(1024d*1024))+" مگابایت";
        if(size>=1024)return f.format(size/1024d)+" کیلوبایت";
        return f.format(size)+" بایت";
    }
}