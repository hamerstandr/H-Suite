package ir.hsuite.companion;

import android.app.*;
import android.content.*;
import android.content.pm.ServiceInfo;
import android.media.*;
import android.media.session.*;
import android.os.*;
import org.json.JSONObject;

/** Explicitly started, non-exported playback. Paired credentials never leave process memory. */
public final class PlaybackService extends Service {
    private static final String CHANNEL="hsuite_music", START="ir.hsuite.companion.START", PLAY="ir.hsuite.companion.PLAY",
        PAUSE="ir.hsuite.companion.PAUSE", STOP="ir.hsuite.companion.STOP";
    private static final int ID=2706;
    interface Observer { void changed(String state); }
    static final class Request {
        final Session session; final JSONObject info; String title; int track;
        String state="preparing"; Observer observer; ManagedStreamLease lease;
        Request(Session s,JSONObject i,int track,Observer o){session=s;info=i;this.track=track;title=titleAt(i,track);observer=o;}
    }
    // Main-thread only: a single active stream, no retained activity after detach.
    private static Request active;
    private static PlaybackService instance;
    static Request current(){return active;}
    static boolean owns(Session s){return active!=null&&active.session==s;}
    static void attach(Session s,Observer o){if(owns(s)){active.observer=o;o.changed(active.state);}}
    static void detach(Session s,Observer o){if(owns(s)&&active.observer==o)active.observer=null;}
    static int trackCount(JSONObject info){
        org.json.JSONArray tracks=info.optJSONArray("audioTracks");
        return tracks==null || tracks.length()>48 ? 0 : tracks.length();
    }
    static String titleAt(JSONObject info,int track){
        String name=track>=0?info.optJSONArray("audioTracks").optString(track):info.optString("audioName");
        name=name.replaceAll("[\\p{Cntrl}/\\\\]"," ").trim();
        if(name.length()>140)name=name.substring(0,140);
        return name.isEmpty()?"آهنگ":name;
    }
    static void start(Context c,Session s,JSONObject i,int track,Observer o){
        if(owns(s)&&instance!=null&&instance.request==active){
            active.lease=null;instance.playTrack(track);
            return;
        }
        if(active!=null||s==null||s.isClosed()||s.remainingAudioMillis()<=0){o.changed("error");return;}
        Request r=new Request(s,i,track,o);active=r;o.changed("preparing");
        try{c.startForegroundService(new Intent(c,PlaybackService.class).setAction(START));}
        catch(RuntimeException e){if(active==r)active=null;o.changed("error");}
    }
    static void startDownload(Context c,Session s,JSONObject i,ManagedStreamLease lease,Observer o){
        if(lease==null||lease.video||s==null||s.isClosed()||s.remainingAudioMillis()<=0){o.changed("error");return;}
        if(owns(s)&&instance!=null&&instance.request==active){
            active.lease=lease;active.observer=o;instance.playTrack(-1);return;
        }
        if(active!=null){o.changed("error");return;}
        Request r=new Request(s,i,-1,o);r.lease=lease;r.title=lease.name;active=r;o.changed("preparing");
        try{c.startForegroundService(new Intent(c,PlaybackService.class).setAction(START));}
        catch(RuntimeException e){if(active==r)active=null;o.changed("error");}
    }
    static void toggle(Session s){if(owns(s)&&instance!=null&&instance.request==active)instance.togglePlayback();}
    static void stop(Session s){
        if(!owns(s))return;
        if(instance!=null&&instance.request==active)instance.finish("stopped");
        else {Request r=active;active=null;if(r.observer!=null)r.observer.changed("stopped");}
    }
    private final Handler main=new Handler(Looper.getMainLooper());
    private Request request;
    private RemoteAudioPlayer player;
    private long playbackGeneration;
    private MediaSession media;
    private AudioManager manager;
    private AudioFocusRequest focus;
    private boolean focused,registered;
    private final Runnable deadline=()->finish("expired");
    private final Runnable pausedTimeout=()->finish("stopped");
    private final BroadcastReceiver noisy=new BroadcastReceiver(){@Override public void onReceive(Context c,Intent i){
        if(AudioManager.ACTION_AUDIO_BECOMING_NOISY.equals(i.getAction()))pausePlayback();
    }};
    @Override public void onCreate(){
        super.onCreate();instance=this;
        NotificationManager nm=getSystemService(NotificationManager.class);
        NotificationChannel channel=new NotificationChannel(CHANNEL,"پخش موسیقی H Suite",NotificationManager.IMPORTANCE_LOW);
        channel.setDescription("کنترل پخش امن موسیقی روی گوشی");channel.setSound(null,null);nm.createNotificationChannel(channel);
        manager=getSystemService(AudioManager.class);
        focus=new AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN)
            .setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build())
            .setWillPauseWhenDucked(true).setOnAudioFocusChangeListener(change->{
                if(change==AudioManager.AUDIOFOCUS_LOSS)finish("stopped");
                else if(change==AudioManager.AUDIOFOCUS_LOSS_TRANSIENT||change==AudioManager.AUDIOFOCUS_LOSS_TRANSIENT_CAN_DUCK)pausePlayback();
            },main).build();
        IntentFilter filter=new IntentFilter(AudioManager.ACTION_AUDIO_BECOMING_NOISY);
        if(Build.VERSION.SDK_INT>=33)registerReceiver(noisy,filter,Context.RECEIVER_NOT_EXPORTED);else registerReceiver(noisy,filter);
        registered=true;
    }
    private PendingIntent action(String action,int code){
        return PendingIntent.getService(this,code,new Intent(this,PlaybackService.class).setAction(action),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
    }
    private PendingIntent openApp(){
        return PendingIntent.getActivity(this,40,new Intent(this,MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
    }
    private Notification notification(){
        boolean playing=request!=null&&"playing".equals(request.state);
        Notification.Builder b=new Notification.Builder(this,CHANNEL).setSmallIcon(R.drawable.hsuite_icon)
            .setContentTitle(request==null?"H Suite":request.title).setContentText("پخش موسیقی از رایانه")
            .setContentIntent(openApp()).setDeleteIntent(action(STOP,43)).setVisibility(Notification.VISIBILITY_PRIVATE)
            .setCategory(Notification.CATEGORY_TRANSPORT).setOnlyAlertOnce(true).setOngoing(playing)
            .addAction(new Notification.Action.Builder(playing?android.R.drawable.ic_media_pause:android.R.drawable.ic_media_play,playing?"مکث":"پخش",action(playing?PAUSE:PLAY,41)).build())
            .addAction(new Notification.Action.Builder(android.R.drawable.ic_menu_close_clear_cancel,"توقف",action(STOP,42)).build());
        if(media!=null)b.setStyle(new Notification.MediaStyle().setMediaSession(media.getSessionToken()).setShowActionsInCompactView(0,1));
        return b.build();
    }
    @Override public int onStartCommand(Intent intent,int flags,int startId){
        String a=intent==null?null:intent.getAction();
        if(START.equals(a)){
            if(request!=null)return START_NOT_STICKY;
            request=active;
            try{
                if(Build.VERSION.SDK_INT>=29)startForeground(ID,notification(),ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PLAYBACK);
                else startForeground(ID,notification());
                if(request!=null){
                    media=new MediaSession(this,"HSuiteMusic");
                    media.setSessionActivity(openApp());
                    media.setCallback(new MediaSession.Callback(){
                        @Override public void onPlay(){playPlayback();}
                        @Override public void onPause(){pausePlayback();}
                        @Override public void onStop(){finish("stopped");}
                        @Override public void onCustomAction(String action,Bundle extras){if(STOP.equals(action))finish("stopped");}
                    },main);
                    updateMetadata();
                    media.setActive(true);publishState();
                }
                if(request==null){stopForeground(STOP_FOREGROUND_REMOVE);stopSelf();return START_NOT_STICKY;}
                updateMediaNotification();
                long remaining=request.session.remainingAudioMillis();
                if(remaining<=0){finish("expired");return START_NOT_STICKY;}
                main.postDelayed(deadline,remaining);
                if(!obtainFocus()){finish("error");return START_NOT_STICKY;}
                playTrack(request.track);
            }catch(RuntimeException e){finish("error");}
        }else if(request!=null){
            if(PLAY.equals(a))playPlayback();else if(PAUSE.equals(a))pausePlayback();else if(STOP.equals(a))finish("stopped");
        }else stopSelf();
        return START_NOT_STICKY;
    }
    private void updateMetadata(){
        if(media==null||request==null)return;
        media.setMetadata(new MediaMetadata.Builder()
            .putString(MediaMetadata.METADATA_KEY_TITLE,request.title)
            .putString(MediaMetadata.METADATA_KEY_ARTIST,"H Suite").build());
    }
    private void playTrack(int track){
        Request current=request;
        if(current==null)return;
        if(current.session.isClosed()||current.session.remainingAudioMillis()<=0){finish("expired");return;}
        if(!obtainFocus()){finish("error");return;}
        if(player!=null)player.close();
        current.track=track;
        current.title=current.lease==null?titleAt(current.info,track):current.lease.name;
        updateMetadata();
        long generation=++playbackGeneration;
        RemoteAudioPlayer.Listener listener=state->main.post(()->{
            if(request!=current||playbackGeneration!=generation)return;
            if("finished".equals(state)&&current.lease==null&&track>=0&&track+1<trackCount(current.info))playTrack(track+1);
            else if("finished".equals(state)||"error".equals(state))finish(state);
            else update(state);
        });
        player=current.lease==null?new RemoteAudioPlayer(this,current.session,track,listener):new RemoteAudioPlayer(this,current.session,current.lease,listener);
        update("preparing");
        player.start();
    }
    private boolean obtainFocus(){if(focused)return true;focused=manager.requestAudioFocus(focus)==AudioManager.AUDIOFOCUS_REQUEST_GRANTED;return focused;}
    private void abandon(){if(focused){focused=false;manager.abandonAudioFocusRequest(focus);}}
    private void playPlayback(){
        if(request==null||player==null)return;
        if(request.session.isClosed()||request.session.remainingAudioMillis()<=0){finish("expired");return;}
        if(!obtainFocus()){finish("error");return;}
        main.removeCallbacks(pausedTimeout);player.play();
    }
    private void pausePlayback(){if(request==null||player==null)return;player.pause();abandon();}
    private void togglePlayback(){if(request==null)return;if(PlaybackPolicy.wantsPause(request.state))pausePlayback();else playPlayback();}
    private void publishState(){
        if(media==null||request==null)return;
        int state=switch(request.state){case "playing"->PlaybackState.STATE_PLAYING;case "paused"->PlaybackState.STATE_PAUSED;default->PlaybackState.STATE_BUFFERING;};
        media.setPlaybackState(new PlaybackState.Builder().setActions(PlaybackState.ACTION_PLAY|PlaybackState.ACTION_PAUSE|PlaybackState.ACTION_PLAY_PAUSE|PlaybackState.ACTION_STOP)
            .addCustomAction(new PlaybackState.CustomAction.Builder(STOP,"توقف",android.R.drawable.ic_menu_close_clear_cancel).build())
            .setState(state,PlaybackState.PLAYBACK_POSITION_UNKNOWN,state==PlaybackState.STATE_PLAYING?1f:0f).build());
    }
    // MediaSession notifications are exempt from the Android 13 notification permission.
    @android.annotation.SuppressLint("NotificationPermission")
    private void updateMediaNotification(){
        if(media!=null)getSystemService(NotificationManager.class).notify(ID,notification());
    }
    private void update(String state){
        Request r=request;if(r==null)return;
        r.state=state;main.removeCallbacks(pausedTimeout);if("paused".equals(state))main.postDelayed(pausedTimeout,5*60*1000L);
        publishState();updateMediaNotification();
        if(r.observer!=null)r.observer.changed(state);
    }
    private void release(String state){
        main.removeCallbacks(deadline);main.removeCallbacks(pausedTimeout);
        Request r=request;request=null;
        if(player!=null){player.close();player=null;}
        abandon();if(media!=null){media.setActive(false);media.release();media=null;}
        if(r!=null){if(active==r)active=null;if(r.observer!=null)r.observer.changed(state);else r.session.close();}
        stopForeground(STOP_FOREGROUND_REMOVE);
    }
    private void finish(String state){release(state);stopSelf();}
    @Override public void onDestroy(){
        release("stopped");if(registered){unregisterReceiver(noisy);registered=false;}if(instance==this)instance=null;
        super.onDestroy();
    }
    @Override public IBinder onBind(Intent i){return null;}
}
