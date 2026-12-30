package ir.hsuite.companion;

import android.app.*;
import android.content.Context;
import android.media.*;
import android.os.*;
import android.view.*;
import android.widget.*;

/** Foreground-only native video: uses certificate-pinned byte ranges; credentials never leave process. */
final class ManagedVideoDialog implements AutoCloseable {
    private final Session session; private final RemoteAudioDataSource source;
    private final HandlerThread thread=new HandlerThread("HSuite-video");
    private final Handler worker,main=new Handler(Looper.getMainLooper());
    private final Dialog dialog;
    private final TextView state;
    private final Button play;
    private final SeekBar seek;
    private final Runnable tick=this::tick;
    private volatile boolean closed;
    private MediaPlayer player;
    private boolean prepared;
    private final AudioManager audio;
    private final AudioFocusRequest focus;
    private volatile boolean focused;
    ManagedVideoDialog(Activity context,Session session,ManagedStreamLease lease){
        this.session=session;source=new RemoteAudioDataSource(session,lease);thread.start();worker=new Handler(thread.getLooper());
        audio=context.getSystemService(AudioManager.class);
        focus=new AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN_TRANSIENT).setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_MOVIE).build())
            .setWillPauseWhenDucked(true).setOnAudioFocusChangeListener(change->{if(change!=AudioManager.AUDIOFOCUS_GAIN)pause();},main).build();
        dialog=new Dialog(context);LinearLayout body=new LinearLayout(context);body.setOrientation(LinearLayout.VERTICAL);
        body.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);body.setPadding(12,12,12,12);
        TextView name=new TextView(context);name.setText(lease.name);name.setMaxLines(2);name.setTextSize(18);body.addView(name);
        SurfaceView surface=new SurfaceView(context);body.addView(surface,new LinearLayout.LayoutParams(-1,0,1));
        state=new TextView(context);state.setText("در حال آماده‌سازی پخش امن…");body.addView(state);
        seek=new SeekBar(context);seek.setEnabled(false);body.addView(seek);
        play=new Button(context);play.setText("مکث / ادامه");play.setEnabled(false);body.addView(play);
        Button close=new Button(context);close.setText("بستن پخش");body.addView(close);
        dialog.setContentView(body);dialog.setOnDismissListener(d->close());
        surface.getHolder().addCallback(new SurfaceHolder.Callback(){
            @Override public void surfaceCreated(SurfaceHolder holder){worker.post(()->start(holder.getSurface()));}
            @Override public void surfaceChanged(SurfaceHolder holder,int format,int w,int h){}
            @Override public void surfaceDestroyed(SurfaceHolder holder){close();}
        });
        play.setOnClickListener(v->worker.post(()->{if(closed||!prepared)return;try{if(player.isPlaying())pauseNow();else if(focused)player.start();else main.post(()->{if(!closed&&requestFocus())worker.post(()->{if(!closed&&prepared)player.start();});});}catch(RuntimeException e){fail();}}));
        close.setOnClickListener(v->close());
        seek.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
            public void onProgressChanged(SeekBar b,int n,boolean user){if(user)worker.post(()->{try{if(!closed&&prepared)player.seekTo(n);}catch(RuntimeException e){fail();}});}
            public void onStartTrackingTouch(SeekBar b){}public void onStopTrackingTouch(SeekBar b){}
        });
        dialog.show();Window w=dialog.getWindow();if(w!=null){w.addFlags(WindowManager.LayoutParams.FLAG_SECURE|WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);w.setLayout(-1,-1);}
        if(!requestFocus()){fail();return;}main.post(tick);
    }
    private boolean requestFocus(){focused=audio.requestAudioFocus(focus)==AudioManager.AUDIOFOCUS_REQUEST_GRANTED;return focused;}
    private void start(Surface surface){
        if(closed||player!=null)return;
        try{
            player=new MediaPlayer();player.setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_MOVIE).build());
            player.setSurface(surface);player.setDataSource(source);
            player.setOnPreparedListener(p->{if(closed)return;prepared=true;int duration=Math.max(0,p.getDuration());main.post(()->{if(!closed){seek.setMax(duration);seek.setEnabled(true);play.setEnabled(true);state.setText("پخش امن از رایانه");}});if(focused)p.start();});
            player.setOnErrorListener((p,what,extra)->{fail();return true;});
            player.setOnCompletionListener(p->main.post(()->{if(!closed)state.setText("پخش به پایان رسید.");}));
            player.prepareAsync();
        }catch(Exception e){fail();}
    }
    private void tick(){
        if(closed)return;
        if(session.isClosed()||session.remainingAudioMillis()<=0){close();return;}
        worker.post(()->{try{if(!closed&&prepared){int p=player.getCurrentPosition();main.post(()->{if(!closed)seek.setProgress(p);});}}catch(RuntimeException e){fail();}});
        main.postDelayed(tick,700);
    }
    private void pause(){worker.post(()->{if(!closed&&prepared)pauseNow();});}
    private void pauseNow(){try{if(player.isPlaying())player.pause();}catch(RuntimeException ignored){}main.post(()->{if(focused){focused=false;audio.abandonAudioFocusRequest(focus);}});}
    private void fail(){main.post(()->{if(closed)return;state.setText("پخش ممکن نشد. قالب فیلم یا اتصال را بررسی کن.");play.setEnabled(false);seek.setEnabled(false);source.close();});}
    @Override public void close(){
        if(closed)return;closed=true;source.close();main.removeCallbacks(tick);
        main.post(()->{if(focused){focused=false;audio.abandonAudioFocusRequest(focus);}if(dialog.isShowing())dialog.dismiss();});
        worker.post(()->{try{if(player!=null)player.release();}catch(RuntimeException ignored){}finally{player=null;thread.quitSafely();}});
    }
}
