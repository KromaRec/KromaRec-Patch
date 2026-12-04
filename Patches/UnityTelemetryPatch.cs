using System;
using UnityEngine.Analytics;

namespace RecNetPlugin.Patches;

internal static class UnityTelemetryPatch
{
    internal static void Apply()
    {
        try
        {
            PerformanceReporting.enabled = false;
            Analytics.enabled = false;
            Analytics.deviceStatsEnabled = false;
            Analytics.limitUserTracking = true;
            if (PerformanceReporting.enabled || Analytics.enabled)
                Plugin.Log.LogWarning("Unity declined the telemetry opt-out.");
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Unity opt-out unavailable ({e.GetType().Name}).");
        }
    }
}
