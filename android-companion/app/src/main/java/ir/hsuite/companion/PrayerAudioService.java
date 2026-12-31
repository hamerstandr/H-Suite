package ir.hsuite.companion;
import android.app.*;
import android.content.*;
import android.media.*;
import android.net.Uri;
import android.os.*;

/** User-opted-in, bounded alarm audio. No device-volume or DND overrides. */
public final class PrayerAudioService extends Service {
 private static final String CHANNEL="calendar_adhan_playback_v1";private static final int ID=631;
 private MediaPlayer player;private final Handler handler=new Handler(Looper.getMainLooper());
 private final Runnable timeout=this::stopSelf;
 private Intent request;private boolean started;
 static String blockReason(Context c){
   if(PrayerAlertPolicy.volumePercent(new CalendarPrefs(c).prefs.getInt("prayerVolumePercent",100))==0)return "بلندی صدای اذان‌گو صفر است";
   AudioManager am=c.getSystemService(AudioManager.class);NotificationManager nm=c.getSystemService(NotificationManager.class);
   int filter=nm.getCurrentInterruptionFilter();
   PrayerAlertPolicy.DndMode dnd=switch(filter){
     case NotificationManager.INTERRUPTION_FILTER_ALL->PrayerAlertPolicy.DndMode.NORMAL;
     case NotificationManager.INTERRUPTION_FILTER_ALARMS->PrayerAlertPolicy.DndMode.ALARMS_ONLY;
     case NotificationManager.INTERRUPTION_FILTER_PRIORITY->PrayerAlertPolicy.DndMode.PRIORITY;
     case NotificationManager.INTERRUPTION_FILTER_NONE->PrayerAlertPolicy.DndMode.TOTAL_SILENCE;
     default->PrayerAlertPolicy.DndMode.UNKNOWN;
   };
   Boolean priorityAllows=null;
   if(dnd==PrayerAlertPolicy.DndMode.PRIORITY&&Build.VERSION.SDK_INT>=28){
     try{
       NotificationManager.Policy policy=Build.VERSION.SDK_INT>=30?nm.getConsolidatedNotificationPolicy():
         nm.isNotificationPolicyAccessGranted()?nm.getNotificationPolicy():null;
       if(policy!=null)priorityAllows=(policy.priorityCategories&NotificationManager.Policy.PRIORITY_CATEGORY_ALARMS)!=0;
     }catch(SecurityException ignored){/* The OS still enforces its policy through USAGE_ALARM. */}
   }
   int mode=am.getMode();
   boolean call=mode==AudioManager.MODE_IN_CALL||mode==AudioManager.MODE_IN_COMMUNICATION||mode==AudioManager.MODE_RINGTONE;
   // Ringer mode controls calls/notifications, not the independent alarm channel.
   return PrayerAlertPolicy.blockReason(PrayerAlertPolicy.dndBlocksAlarm(dnd,priorityAllows),
       am.getStreamVolume(AudioManager.STREAM_ALARM),am.isMusicActive(),call);
 }
 static boolean allowed(Context c){return blockReason(c).isEmpty();}
 @Override public IBinder onBind(Intent i){return null;}
 @Override public int onStartCommand(Intent intent,int flags,int startId){
   if(intent==null||"stop".equals(intent.getAction())){stopSelf();return START_NOT_STICKY;}
   release();request=intent;started=false;
   CalendarPrefs p=new CalendarPrefs(this);String uri=p.playbackUri();boolean preview="preview".equals(intent.getAction());
   NotificationManager nm=getSystemService(NotificationManager.class);NotificationChannel ch=new NotificationChannel(CHANNEL,"پخش اختیاری صدای اوقات شرعی",NotificationManager.IMPORTANCE_LOW);ch.setSound(null,null);nm.createNotificationChannel(ch);
   PendingIntent stop=PendingIntent.getService(this,632,new Intent(this,PrayerAudioService.class).setAction("stop"),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
   Notification n=new Notification.Builder(this,CHANNEL).setSmallIcon(R.drawable.hsuite_icon).setContentTitle("پخش "+p.audioName())
      .setContentText("صدای هشدار • توقف در هر لحظه").addAction(new Notification.Action.Builder(android.R.drawable.ic_media_pause,"توقف",stop).build()).setOngoing(true).build();
   try{startForeground(ID,n);}catch(RuntimeException ex){fail("اجرای سرویس پخش مجاز نبود");return START_NOT_STICKY;}
   if((!preview&&!p.audioEnabled())||uri.isEmpty()||!PrayerAlarm.notificationAllowed(this)){fail("صدای انتخابی یا مجوز اعلان در دسترس نیست");return START_NOT_STICKY;}
   String reason=blockReason(this);if(!reason.isEmpty()){fail(reason);return START_NOT_STICKY;}
   try{
     player=new MediaPlayer();
     player.setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_ALARM)
       .setContentType(PrayerSound.builtIn(p.audioChoice())?AudioAttributes.CONTENT_TYPE_SONIFICATION:AudioAttributes.CONTENT_TYPE_SPEECH).build());
     player.setWakeMode(this,PowerManager.PARTIAL_WAKE_LOCK);
     player.setDataSource(this,Uri.parse(uri));player.setOnCompletionListener(x->{if(x==player)stopSelf();});
     player.setOnErrorListener((x,w,e)->{if(x==player)fail("فایل صوتی قابل پخش نیست");return true;});
     player.setOnPreparedListener(x->{
       if(x!=player)return;
       String blocked=blockReason(this);
       if(!blocked.isEmpty()){fail(blocked);return;}
       if(!preview&&!new CalendarPrefs(this).audioEnabled()){stopSelf();return;}
       try{float volume=PrayerAlertPolicy.volumeGain(new CalendarPrefs(this).prefs.getInt("prayerVolumePercent",100));x.setVolume(volume,volume);x.start();started=true;handler.removeCallbacks(timeout);handler.removeCallbacks(prepareTimeout);PrayerAlarm.recordStatus(this,preview?"پیش‌شنوی صدای انتخابی آغاز شد":"پخش صدای انتخابی آغاز شد");handler.postDelayed(timeout,preview?30000:180000);handler.postDelayed(playbackMonitor,500);}
       catch(RuntimeException ex){fail("پخش فایل صوتی آغاز نشد");}
     });
     player.prepareAsync();handler.postDelayed(prepareTimeout,12000);
   }catch(Exception e){fail("فایل صوتی یا مجوز آن در دسترس نیست");}
   return START_NOT_STICKY;
 }
 private final Runnable prepareTimeout=()->{if(!started)fail("آماده‌سازی صدا بیش از حد طول کشید");};
 private final Runnable playbackMonitor=new Runnable(){@Override public void run(){
   if(!started||player==null)return;
   String blocked=blockReason(PrayerAudioService.this);
   if(!blocked.isEmpty()){PrayerAlarm.recordStatus(PrayerAudioService.this,"پخش متوقف شد: "+blocked);stopSelf();return;}
   float volume=PrayerAlertPolicy.volumeGain(new CalendarPrefs(PrayerAudioService.this).prefs.getInt("prayerVolumePercent",100));
   try{player.setVolume(volume,volume);}catch(RuntimeException ignored){stopSelf();return;}
   handler.postDelayed(this,500);
 }};
 private void fail(String reason){if(!started)PrayerAlarm.fallback(this,request,reason);else PrayerAlarm.recordStatus(this,reason);stopSelf();}
 private void release(){handler.removeCallbacks(timeout);handler.removeCallbacks(prepareTimeout);handler.removeCallbacks(playbackMonitor);if(player!=null){try{player.release();}catch(RuntimeException ignored){}player=null;}}
 @Override public void onDestroy(){release();stopForeground(STOP_FOREGROUND_REMOVE);super.onDestroy();}
}
