package ir.hsuite.companion;

import java.io.IOException;
import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** Only verified, bounded single byte ranges from the approved H Suite media route. */
final class AudioRange {
    static final int CHUNK=131072, LIMIT=Session.LIMIT;
    private static final Pattern HEADER=Pattern.compile("bytes ([0-9]+)-([0-9]+)/([0-9]+)");
    final long start,end,total;
    AudioRange(long s,long e,long t){start=s;end=e;total=t;}
    static AudioRange check(String header,String mime,long requestedStart,long requestedEnd,long contentLength,long knownTotal) throws IOException {
        return check(header,mime,requestedStart,requestedEnd,contentLength,knownTotal,false);
    }
    static AudioRange check(String header,String mime,long requestedStart,long requestedEnd,long contentLength,long knownTotal,boolean video) throws IOException {
        if(header==null||mime==null||requestedStart<0||requestedEnd<requestedStart||requestedEnd-requestedStart>=CHUNK)
            throw new IOException("Invalid audio response");
        String format=mime.split(";",2)[0].trim().toLowerCase(Locale.ROOT);
        if(!(video?format.matches("video/(mp4|webm|3gpp|quicktime|x-m4v)"):format.matches("audio/(mpeg|mp3|wav|x-wav|flac|ogg|mp4|aac|x-m4a|m4a|x-flac|x-aac)")))throw new IOException("Audio format not supported");
        Matcher m=HEADER.matcher(header);
        if(!m.matches())throw new IOException("Missing byte range");
        try {
            long s=Long.parseLong(m.group(1)),e=Long.parseLong(m.group(2)),t=Long.parseLong(m.group(3));
            if(t<=0||t>LIMIT||s!=requestedStart||e!=Math.min(requestedEnd,t-1)||s>e||e>=t||
                contentLength!=e-s+1||(knownTotal!=-1&&knownTotal!=t))throw new IOException("Inconsistent audio range");
            return new AudioRange(s,e,t);
        }catch(NumberFormatException e){throw new IOException("Invalid byte range");}
    }
}