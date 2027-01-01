package ir.hsuite.companion;

/** Only a server-advertised full mode for the pinned current trusted session
 * changes the UI. A legacy boolean alone never grants wider behavior. */
final class DownloadApprovalMode {
    static boolean full(boolean downloadScope,String mode,boolean approved,String advertisedPin,String observedPin,long remaining){
        return downloadScope&&"trusted-full".equals(mode)&&approved&&advertisedPin!=null&&
            advertisedPin.matches("[0-9A-F]{64}")&&advertisedPin.equals(observedPin)&&remaining>0&&remaining<=900000L;
    }
}
