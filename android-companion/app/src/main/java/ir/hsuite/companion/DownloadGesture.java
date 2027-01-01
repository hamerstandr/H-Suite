package ir.hsuite.companion;

/** One-shot page provenance for a real native tap. This never stores a link
 * discovered in hidden player traffic or reuses a signed redirect. */
final class DownloadGesture {
    static final long MAX_AGE_MS=2500;
    private String page;
    private long at=-1;
    void tap(String page,long now){clear();String official=RemoteLink.officialEpisodePage(page);if(official!=null){this.page=official;at=now;}}
    void clear(){page=null;at=-1;}
    String takeOfficial(String target,long now){
        String source=page;long elapsed=now-at;boolean fresh=at>=0&&elapsed>=0&&elapsed<=MAX_AGE_MS;
        clear();
        return fresh?RemoteLink.officialEpisodeDownload(source,target):null;
    }
}
