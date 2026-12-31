package ir.hsuite.companion;
import android.app.job.JobParameters;
import android.app.job.JobService;
import java.util.HashMap;
import java.util.Map;

/** Opt-in official-table refresh constrained to network by Android's JobScheduler. */
public final class OfficialPrayerJob extends JobService {
 static final int PERIODIC=6191,ONLINE=6192;
 private final Map<Integer,JobParameters> active=new HashMap<>();
 @Override public boolean onStartJob(JobParameters params){
   CalendarPrefs prefs=new CalendarPrefs(this);
   int id=params.getJobId();active.put(id,params);
   if(OfficialPrayerSource.refresh(this,prefs,()->{
     if(active.get(id)==params){active.remove(id);jobFinished(params,false);}
   }))return true;
   active.remove(id);return false;
 }
 @Override public boolean onStopJob(JobParameters params){
   active.remove(params.getJobId());
   // Periodic job renews automatically; retry one-off on a transient system stop.
   return params.getJobId()==ONLINE&&new CalendarPrefs(this).officialEnabled();
 }
}
