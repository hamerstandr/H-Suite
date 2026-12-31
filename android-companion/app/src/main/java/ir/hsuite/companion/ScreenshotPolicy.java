package ir.hsuite.companion;

/** Manual capture is for foreground ordinary browser content only; PC pages fail closed. */
final class ScreenshotPolicy {
    private ScreenshotPolicy() {}
    static boolean browserAllowed(boolean browserPage, boolean foreground, boolean mounted) {
        return browserPage && foreground && mounted;
    }
}
