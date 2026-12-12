using System;
using UnityAnalytics = global::UnityEngine.Analytics.Analytics;
using PerformanceReporting = global::UnityEngine.Analytics.PerformanceReporting;

namespace RecNetPlugin.Patches;

internal static class UnityTelemetryPatch
{
    private static int retryThread;

    internal static void Reset() => System.Threading.Interlocked.Exchange(ref retryThread, 0);

    internal static void RetryOnce()
    {
        if (System.Threading.Interlocked.CompareExchange(ref retryThread, 0, Environment.CurrentManagedThreadId) == Environment.CurrentManagedThreadId)
            Apply(false);
    }

    internal static void Apply(bool allowRetry = true)
    {
        // Resolve each optional API inside its own call boundary.
        // Request tracking limits before shutting down Unity collection.
        TryOptOut(() => UnityAnalytics.limitUserTracking = true);
        TryOptOut(() => UnityAnalytics.deviceStatsEnabled = false);
        TryOptOut(() => UnityAnalytics.enabled = false);
        TryOptOut(() => PerformanceReporting.enabled = false);
        TryOptOut(() =>
        {
            if (PerformanceReporting.enabled || UnityAnalytics.enabled ||
                UnityAnalytics.deviceStatsEnabled || !UnityAnalytics.limitUserTracking)
            {
                if (allowRetry) System.Threading.Interlocked.Exchange(ref retryThread, Environment.CurrentManagedThreadId);
                else Plugin.Log.LogWarning("Unity declined one or more telemetry preferences after startup.");
            }
        });
    }

    private static void TryOptOut(Action apply)
    {
        try { apply(); }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"Unity opt-out unavailable ({error.GetType().Name}).");
        }
    }
}
