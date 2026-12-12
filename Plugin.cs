using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace RecNetPlugin;

[BepInPlugin(Id, "KromaRec Patch (20230414)", "0.5.4")]
public class Plugin : BasePlugin
{
    internal const string Id = "net.kromarec.patch";
    internal static new ManualLogSource Log;
    internal static ClientSettings Settings;
    internal static readonly PhotonTicketCache Tickets = new();
    internal static ConfigEntry<bool> Debug { get; private set; }
    internal static ConfigEntry<bool> DisableTelemetry { get; private set; }

    private Harmony harmony;

    public override void Load()
    {
        if (harmony != null) return;
        Log = base.Log;
        var enabled = Config.Bind("General", "Enabled", true, "Enable the KromaRec client integration.");
        Debug = Config.Bind("General", "Debug", false, "Log discovery and sanitized HTTP outcomes.");
        var backend = Config.Bind("Backend", "BaseUrl", "https://ns.rec.test", "RecNet discovery HTTPS origin.");
        var match = Config.Bind("Backend", "MatchUrl", "", "Optional match HTTPS origin. Leave empty to use the validated discovery directory.");
        var host = Config.Bind("Photon", "NameServerHost", "192.168.1.219", "Luxon NameServer DNS name or IPv4 address.");
        var port = Config.Bind("Photon", "NameServerPort", 5058, "Luxon NameServer UDP port.");
        var region = Config.Bind("Photon", "Region", "eu", "Luxon region.");
        var app = Config.Bind("Photon", "RealtimeAppId", "7a6eafd9-8a49-47bd-98da-c743525a3e72", "KromaRec Realtime UUID.");
        DisableTelemetry = Config.Bind("Analytics", "DisableTelemetry", true,
            "Request the Unity Analytics and Performance Reporting opt-outs.");

        if (!enabled.Value)
        {
            Log.LogInfo("KromaRec client integration disabled.");
            return;
        }

        try
        {
            Settings = ClientSettings.Parse(backend.Value, match.Value, host.Value, port.Value, region.Value, app.Value);
        }
        catch (ArgumentException error)
        {
            Log.LogError(error.Message);
            return;
        }

        harmony = new Harmony(Id);
        try
        {
            Patches.TicketAuth.Install(harmony);
            harmony.CreateClassProcessor(typeof(Patches.DiscoveryPatch)).Patch();
            harmony.CreateClassProcessor(typeof(Patches.PhotonPatches)).Patch();
            harmony.CreateClassProcessor(typeof(Patches.SendRequestPatch)).Patch();
        }
        catch (Exception error)
        {
            Unload();
            Log.LogError($"Could not install required hooks ({error.GetType().Name}).");
            return;
        }
        if (DisableTelemetry.Value)
            Patches.UnityTelemetryPatch.Apply();
        Log.LogInfo("KromaRec 0.5.4 hooks installed.");
    }

    public override bool Unload()
    {
        if (harmony == null) return true;
        try
        {
            harmony.UnpatchSelf();
            harmony = null;
            return true;
        }
        catch (Exception error)
        {
            Log.LogError($"Hook cleanup failed ({error.GetType().Name}). Restart the game.");
            return false;
        }
        finally
        {
            Patches.UnityTelemetryPatch.Reset();
            Patches.SendRequestPatch.Reset();
        }
    }
}
