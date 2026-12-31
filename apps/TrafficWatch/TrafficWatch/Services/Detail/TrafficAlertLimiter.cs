using System;

namespace TrafficWatch.Services.Detail;

// Passive sampling does not create notifications by default. An opted-in peak alert
// needs sustained traffic, hysteresis, and a monotonic global cooldown.
internal sealed class TrafficAlertLimiter
{
    internal const string SettingKey = "TrafficPeakNotifications";
    private const double MinimumBytesPerSecond = 1024 * 1024;
    private const double SustainMs = 3000;
    private const long CooldownMs = 10 * 60 * 1000;
    private double peakRate, sustainedMs;
    private bool armed = true;
    private long lastAlertMs = -CooldownMs;

    internal bool Observe(long bytes, double sampleMs, long nowMs, bool enabled)
    {
        if (!double.IsFinite(sampleMs) || sampleMs <= 0 || sampleMs > 5000 || bytes < 0)
        {
            sustainedMs = 0;
            return false;
        }
        double rate = bytes * 1000d / sampleMs;
        if (!double.IsFinite(rate)) { sustainedMs = 0; return false; }
        peakRate = Math.Max(peakRate, rate);
        double threshold = Math.Max(MinimumBytesPerSecond, peakRate * .8);
        if (!enabled) { sustainedMs = 0; armed = true; return false; }
        if (rate <= threshold * .6) { sustainedMs = 0; armed = true; return false; }
        if (rate < threshold || !armed) { sustainedMs = 0; return false; }
        // Count at most one second per sample, so one delayed tick cannot qualify.
        sustainedMs += Math.Min(sampleMs, 1000);
        if (sustainedMs < SustainMs) return false;
        sustainedMs = 0;
        armed = false;
        if (nowMs - lastAlertMs < CooldownMs) return false;
        lastAlertMs = nowMs;
        return true;
    }
}
