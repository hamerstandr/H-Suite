package ir.hsuite.companion;
final class PlaybackPolicy {
    static final long SESSION_NANOS=15L*60*1_000_000_000L;
    static long remainingMillis(long opened,long now){
        long elapsed=now-opened;
        if(elapsed<0||elapsed>=SESSION_NANOS)return 0;
        return (SESSION_NANOS-elapsed)/1_000_000L;
    }
    static boolean wantsPause(String state){return "playing".equals(state)||"preparing".equals(state);}
    static final class Intent {
        private boolean play=true;
        boolean wantsPlay(){return play;}
        void play(){play=true;}
        void pause(){play=false;}
    }
}