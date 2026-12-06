using System;
using UnityAnalytics = global::UnityEngine.Analytics.Analytics;
using PerformanceReporting = global::UnityEngine.Analytics.PerformanceReporting;

namespace RecNetPlugin.Patches;

internal static class UnityTelemetryPatch
{
    internal static void Apply()
    {
        // Resolve each optional API inside its own call boundary.
        TryOptOut(() => PerformanceReporting.enabled = false);
        TryOptOut(() => UnityAnalytics.deviceStatsEnabled = false);
        TryOptOut(() => UnityAnalytics.limitUserTracking = true);
        TryOptOut(() => UnityAnalytics.enabled = false);
        TryOptOut(() =>
        {
            if (PerformanceReporting.enabled || UnityAnalytics.enabled ||
                UnityAnalytics.deviceStatsEnabled || !UnityAnalytics.limitUserTracking)
                Plugin.Log.LogWarning("Unity declined one or more telemetry preferences.");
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
