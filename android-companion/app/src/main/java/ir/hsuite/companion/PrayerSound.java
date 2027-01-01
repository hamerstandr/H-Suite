package ir.hsuite.companion;

/** Original alert variants, deliberately not represented as recorded adhan. */
final class PrayerSound {
 static final String[] LABELS={"اعلان معمول اندروید","هشدار ملایم","هشدار روشن دو ضرب","طنین کوتاه","فایل اذان شخصی"};
 static final int SYSTEM=0,LOCAL=4;
 private PrayerSound(){}
 static int valid(int choice){return choice>=0&&choice<LABELS.length?choice:SYSTEM;}
 static boolean builtIn(int choice){return choice>=1&&choice<=3;}
 static boolean playable(int choice,String uri){return builtIn(choice)||choice==LOCAL&&uri!=null&&!uri.isEmpty();}
 // Changing the tone must not silently revoke an existing, explicit playback choice.
 static boolean retainPlayback(boolean previouslyEnabled,int newChoice,String uri){return previouslyEnabled&&playable(newChoice,uri);}
}
