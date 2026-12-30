package ir.hsuite.companion;

import android.content.Context;
import android.media.AudioAttributes;
import android.media.MediaPlayer;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.PowerManager;

/** Serializes decoder calls off the UI thread; closing also aborts active network reads. */
final class RemoteAudioPlayer {
    interface Listener{void changed(String state);}
    private final Context context;
    private final HandlerThread thread;
    private final Handler handler;
    private final RemoteAudioDataSource source;
    private final Listener listener;
    private volatile boolean closed;
    private MediaPlayer player;
    private boolean prepared;
    private final PlaybackPolicy.Intent desired=new PlaybackPolicy.Intent();
    RemoteAudioPlayer(Context context,Session session,int track,Listener listener){
        this(context,new RemoteAudioDataSource(session,track),listener);
    }
    RemoteAudioPlayer(Context context,Session session,ManagedStreamLease lease,Listener listener){this(context,new RemoteAudioDataSource(session,lease),listener);}
    private RemoteAudioPlayer(Context context,RemoteAudioDataSource source,Listener listener){
        this.context=context.getApplicationContext();this.source=source;this.listener=listener;
        thread=new HandlerThread("H-Suite-audio");thread.start();handler=new Handler(thread.getLooper());
    }
    private void changed(String state){if(!closed)listener.changed(state);}
    void start(){
        handler.post(()->{
            if(closed)return;
            try{
                player=new MediaPlayer();
                player.setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build());
                player.setWakeMode(context,PowerManager.PARTIAL_WAKE_LOCK);
                player.setOnPreparedListener(p->{if(closed)return;prepared=true;applyDesired();});
                player.setOnCompletionListener(p->{if(!closed)changed("finished");});
                player.setOnErrorListener((p,what,extra)->{fail();return true;});
                player.setDataSource(source);
                if(!closed)player.prepareAsync();
            }catch(Exception e){fail();}
        });
    }
    void play(){handler.post(()->{if(closed)return;desired.play();if(prepared)applyDesired();else changed("preparing");});}
    void pause(){handler.post(()->{if(closed)return;desired.pause();if(prepared)applyDesired();else changed("paused");});}
    private void applyDesired(){
        try{
            if(desired.wantsPlay()){if(!player.isPlaying())player.start();changed("playing");}
            else{if(player.isPlaying())player.pause();changed("paused");}
        }catch(RuntimeException e){fail();}
    }
    private void fail(){
        if(closed)return;
        changed("error");close();
    }
    void close(){
        if(closed)return;
        closed=true;source.close();
        handler.post(()->{try{if(player!=null)player.release();}catch(RuntimeException ignored){}finally{player=null;prepared=false;thread.quitSafely();}});
    }
}
