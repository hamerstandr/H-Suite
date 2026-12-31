package ir.hsuite.companion;
import android.app.*;
import android.content.*;
import android.media.*;
import android.net.Uri;
import android.os.*;

/** Plays a selected original alert or explicitly chosen persisted local audio, at most 3 minutes.
 * No focus request, volume changes, or playback over other music. */
public final class PrayerAudioService extends Service {
 private static final String CHANNEL="calendar_adhan_playback_v1";private static final int ID=631;
 private MediaPlayer player;private final Handler handler=new Handler(Looper.getMainLooper());
 private final Runnable timeout=this::stopSelf;
 static boolean allowed(Context c){
   AudioManager am=c.getSystemService(AudioManager.class);NotificationManager nm=c.getSystemService(NotificationManager.class);
   return !am.isMusicActive()&&am.getRingerMode()==AudioManager.RINGER_MODE_NORMAL&&am.getStreamVolume(AudioManager.STREAM_NOTIFICATION)>0&&
     nm.getCurrentInterruptionFilter()==NotificationManager.INTERRUPTION_FILTER_ALL;
 }
 @Override public IBinder onBind(Intent i){return null;}
 @Override public int onStartCommand(Intent intent,int flags,int startId){
   if(intent==null||"stop".equals(intent.getAction())){stopSelf();return START_NOT_STICKY;}
   CalendarPrefs p=new CalendarPrefs(this);String uri=p.playbackUri();boolean preview="preview".equals(intent.getAction());
   NotificationManager nm=getSystemService(NotificationManager.class);NotificationChannel ch=new NotificationChannel(CHANNEL,"پخش اختیاری صدای اوقات شرعی",NotificationManager.IMPORTANCE_LOW);ch.setSound(null,null);nm.createNotificationChannel(ch);
   PendingIntent stop=PendingIntent.getService(this,632,new Intent(this,PrayerAudioService.class).setAction("stop"),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
   Notification n=new Notification.Builder(this,CHANNEL).setSmallIcon(R.drawable.hsuite_icon).setContentTitle("پخش "+p.audioName())
      .setContentText("صدای محلی • توقف در هر لحظه").addAction(new Notification.Action.Builder(android.R.drawable.ic_media_pause,"توقف",stop).build()).setOngoing(true).build();
   startForeground(ID,n);
   if((!preview&&!p.audioEnabled())||uri.isEmpty()||!allowed(this)||!PrayerAlarm.notificationAllowed(this)){stopSelf();return START_NOT_STICKY;}
   release();
   try{
     player=new MediaPlayer();player.setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_NOTIFICATION_EVENT).setContentType(PrayerSound.builtIn(p.audioChoice())?AudioAttributes.CONTENT_TYPE_SONIFICATION:AudioAttributes.CONTENT_TYPE_SPEECH).build());
     player.setDataSource(this,Uri.parse(uri));player.setOnCompletionListener(x->stopSelf());player.setOnErrorListener((x,w,e)->{stopSelf();return true;});
     player.setOnPreparedListener(x->{if(allowed(this)&&(preview||new CalendarPrefs(this).audioEnabled())){x.start();handler.postDelayed(timeout,preview?30000:180000);}else stopSelf();});
     player.prepareAsync();handler.postDelayed(timeout,preview?35000:185000);
   }catch(Exception e){stopSelf();}
   return START_NOT_STICKY;
 }
 private void release(){handler.removeCallbacks(timeout);if(player!=null){try{player.release();}catch(RuntimeException ignored){}player=null;}}
 @Override public void onDestroy(){release();stopForeground(STOP_FOREGROUND_REMOVE);super.onDestroy();}
}
