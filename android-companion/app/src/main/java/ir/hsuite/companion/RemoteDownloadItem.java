package ir.hsuite.companion;

import java.util.Locale;
import java.text.NumberFormat;

/** Metadata only. File names never become URL paths; the integer ID identifies the desktop snapshot. */
final class RemoteDownloadItem {
    static final int MAX_ROWS=48,MAX_NAME=180;
    final int id;
    final String name,state;
    final long size;
    RemoteDownloadItem(Object id,Object name,Object size,Object state){
        this.id=(int)wholeNumber(id,Integer.MAX_VALUE,"Invalid id");
        this.size=wholeNumber(size,Long.MAX_VALUE,"Invalid size");
        if(!(name instanceof String)||((String)name).length()>MAX_NAME)throw new IllegalArgumentException("Invalid filename");
        this.name=safeName((String)name,"فایل");
        if(!(state instanceof String)||!((String)state).matches("completed|downloading|queued|paused|failed|cancelled"))throw new IllegalArgumentException("Invalid download state");
        this.state=(String)state;
    }
    private static long wholeNumber(Object o,long max,String error){
        // A JSON fractional number, infinity, numeric string or boolean is never an ID/size.
        if(!(o instanceof Integer||o instanceof Long||o instanceof Short||o instanceof Byte))throw new IllegalArgumentException(error);
        long value=((Number)o).longValue();
        if(value<0||value>max)throw new IllegalArgumentException(error);
        return value;
    }
    boolean canReceive(){return state.equals("completed")&&size>0&&size<=Session.LIMIT;}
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
        case "queued"->"در صف";
        case "paused"->"متوقف";
        case "failed"->"ناموفق";
        case "cancelled"->"لغوشده";
        default->"نامشخص";
    };}
    String sizeLabel(){
        NumberFormat f=NumberFormat.getNumberInstance(Locale.forLanguageTag("fa-IR"));f.setMaximumFractionDigits(1);
        if(size>=1024L*1024*1024)return f.format(size/(1024d*1024*1024))+" گیگابایت";
        if(size>=1024L*1024)return f.format(size/(1024d*1024))+" مگابایت";
        if(size>=1024)return f.format(size/1024d)+" کیلوبایت";
        return f.format(size)+" بایت";
    }
}