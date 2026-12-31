package ir.hsuite.companion;
import android.app.job.JobParameters;
import android.app.job.JobService;
import java.util.HashSet;
import java.util.Set;

/** Opt-in official-table refresh constrained to network by Android's JobScheduler. */
public final class OfficialPrayerJob extends JobService {
 static final int PERIODIC=6191,ONLINE=6192;
 private final Set<JobParameters> active=new HashSet<>();
 @Override public boolean onStartJob(JobParameters params){
   CalendarPrefs prefs=new CalendarPrefs(this);
   active.add(params);
   if(OfficialPrayerSource.refresh(this,prefs,()->{
     if(active.remove(params))jobFinished(params,false);
   }))return true;
   active.remove(params);return false;
 }
 @Override public boolean onStopJob(JobParameters params){
   active.remove(params);
   // Periodic job renews automatically; retry one-off on a transient system stop.
   return params.getJobId()==ONLINE&&new CalendarPrefs(this).officialEnabled();
 }
}
