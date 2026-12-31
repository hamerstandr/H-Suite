package ir.hsuite.companion;
import java.time.*;

/** A fix belongs to this device only; a denied permission or stale fix always falls back. */
final class PrayerLocationPolicy {
 private PrayerLocationPolicy(){}
 static final long MAX_AGE_MS=24*60*60*1000L;
 static boolean validCoordinates(double lat,double lon){return Double.isFinite(lat)&&Double.isFinite(lon)&&Math.abs(lat)<=90&&Math.abs(lon)<=180;}
 static boolean usable(boolean travel,boolean permitted,long measured,long now){return travel&&permitted&&measured>0&&measured<=now&&now-measured<=MAX_AGE_MS;}
 static PrayerTimes.City choose(PrayerTimes.City fixed,PrayerTimes.City travel,boolean enabled,boolean permitted,long measured,long now){return travel!=null&&usable(enabled,permitted,measured,now)?travel:fixed;}
 static String key(PrayerTimes.City c){return c.name+"|"+c.latitude+"|"+c.longitude+"|"+c.zone.getId();}
}
