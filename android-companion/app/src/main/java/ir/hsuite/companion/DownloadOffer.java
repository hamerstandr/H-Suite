package ir.hsuite.companion;

/** A download window is shown for explicit selection, but invalid candidates
 * never reach the Windows enqueue path or appear in an error dialog. */
final class DownloadOffer {
    enum Unavailable {
        NO_LINK, PLAYBACK_PAGE, NOT_PUBLIC_DIRECT
    }
    final String direct;
    final Unavailable unavailable;
    private DownloadOffer(String direct,Unavailable unavailable){this.direct=direct;this.unavailable=unavailable;}
    static DownloadOffer classify(String candidate){
        if(candidate==null||candidate.trim().isEmpty())return new DownloadOffer(null,Unavailable.NO_LINK);
        if(RemoteLink.playbackPage(candidate))return new DownloadOffer(null,Unavailable.PLAYBACK_PAGE);
        try{return new DownloadOffer(RemoteLink.direct(candidate),null);}
        catch(IllegalArgumentException e){return new DownloadOffer(null,Unavailable.NOT_PUBLIC_DIRECT);}
    }
    boolean canStart(){return direct!=null&&unavailable==null;}
}
