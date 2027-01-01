package ir.hsuite.companion;

/** Keeps phone navigation separate from optional authenticated PC operations. */
final class BrowserAccessPolicy {
    enum PhoneNetwork { UNKNOWN, AVAILABLE, OFFLINE }
    private BrowserAccessPolicy(){}
    static boolean allowTrustedReconnect(boolean browserOpen,boolean busy,boolean hasSession,boolean saved){return !browserOpen&&!busy&&!hasSession&&saved;}
    static boolean preserveBrowserOnDisconnect(boolean browserOpen){return browserOpen;}
    static boolean allowPopup(boolean active,boolean closed,boolean gesture,boolean dialog){return active&&!closed&&gesture&&!dialog;}
    static boolean remoteDownloadReady(boolean hasSession,boolean closed,long remainingMillis,boolean featureEnabled){return hasSession&&!closed&&remainingMillis>0&&featureEnabled;}
    static boolean remoteDownloadPermissionMissing(boolean hasSession,boolean closed,long remainingMillis,boolean featureEnabled,boolean reachable){return hasSession&&!closed&&remainingMillis>0&&!featureEnabled&&reachable;}
    static boolean toolbarEnabled(boolean browserOpen,boolean remoteAction,boolean busy){return !busy||(browserOpen&&!remoteAction);}
    static PhoneNetwork phoneNetwork(boolean managerKnown,boolean activeNetwork,boolean internetCapability){
        if(!managerKnown)return PhoneNetwork.UNKNOWN;
        return activeNetwork&&internetCapability?PhoneNetwork.AVAILABLE:PhoneNetwork.OFFLINE;
    }
}
