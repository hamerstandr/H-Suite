package ir.hsuite.companion;

import android.media.MediaDataSource;
import java.io.*;
import javax.net.ssl.HttpsURLConnection;

/** Progressive seekable audio over the same certificate-pinned paired HTTPS session.
 * Neither a full-track copy nor credentials are persisted. One bounded chunk is kept in memory.
 */
final class RemoteAudioDataSource extends MediaDataSource {
    private final Session session;
    private final int track;
    private final ManagedStreamLease lease;
    private volatile HttpsURLConnection active;
    private volatile boolean closed;
    private long length=-1, cacheStart=-1;
    private byte[] cache;
    RemoteAudioDataSource(Session session,int track){this.session=session;this.track=track;this.lease=null;}
    RemoteAudioDataSource(Session session,ManagedStreamLease lease){this.session=session;this.track=-1;this.lease=lease;this.length=lease.size;}
    private void ensure(long position)throws IOException {
        if(closed||session.isClosed()||session.remainingAudioMillis()<=0)throw new IOException("Audio session closed");
        if(cache!=null&&position>=cacheStart&&position-cacheStart<cache.length)return;
        long start=(position/AudioRange.CHUNK)*AudioRange.CHUNK;
        long end=start+AudioRange.CHUNK-1;
        HttpsURLConnection c=null;
        try {
            c=lease==null?session.openAudio(track,start,end):session.openManagedStream(lease,start,end);active=c;
            if(closed||session.isClosed()||session.remainingAudioMillis()<=0)throw new IOException("Audio session closed");
            int status=c.getResponseCode();
            if(status!=206)throw new ConnectionFailure.Refused(status);
            if(lease!=null&&(c.getContentType()==null||!lease.mime.equalsIgnoreCase(c.getContentType().split(";",2)[0].trim())))throw new IOException("Unexpected media format");
            AudioRange range=AudioRange.check(c.getHeaderField("Content-Range"),c.getContentType(),
                start,end,c.getContentLengthLong(),length,lease!=null&&lease.video);
            int bytes=(int)(range.end-range.start+1);byte[] part=new byte[bytes];
            try(InputStream in=c.getInputStream()){
                int received=0,n;
                while(received<bytes&&(n=in.read(part,received,bytes-received))>0)received+=n;
                if(received!=bytes||in.read()!=-1)throw new IOException("Incomplete audio range");
            }
            if(closed||session.isClosed()||session.remainingAudioMillis()<=0)throw new IOException("Audio session closed");
            length=range.total;cache=part;cacheStart=start;
        }catch(Exception e){if(e instanceof IOException)throw (IOException)e;throw new IOException("Protected audio connection failed",e);}
        finally{if(c!=null)c.disconnect();if(active==c)active=null;}
    }
    @Override public synchronized long getSize()throws IOException {
        if(closed||session.isClosed()||session.remainingAudioMillis()<=0)throw new IOException("Audio session closed");
        if(length<0)ensure(0);
        return length;
    }
    @Override public synchronized int readAt(long position,byte[] buffer,int offset,int size)throws IOException {
        if(closed||session.isClosed()||session.remainingAudioMillis()<=0)throw new IOException("Audio session closed");
        if(position<0||offset<0||size<0||offset>buffer.length-size)throw new IOException("Invalid read");
        if(size==0)return 0;
        if(position>=getSize())return -1;
        ensure(position);
        int start=(int)(position-cacheStart);
        int count=Math.min(size,cache.length-start);
        System.arraycopy(cache,start,buffer,offset,count);
        return count;
    }
    @Override public void close(){
        closed=true;HttpsURLConnection c=active;
        if(c!=null){Thread cancellation=new Thread(c::disconnect,"H-Suite-audio-disconnect");cancellation.setDaemon(true);cancellation.start();}
    }
}