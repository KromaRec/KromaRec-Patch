using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace RecNetPlugin;

[BepInPlugin(Id, "KromaRec Patch (20230414)", "0.6.0")]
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
        // Check before Bind can persist a silently collapsed duplicate.
        try
        {
            if (System.IO.File.Exists(Config.ConfigFilePath))
                ClientSettings.CheckUnique(System.IO.File.ReadLines(Config.ConfigFilePath));
        }
        catch (Exception e)
        {
            Log.LogError(e is ArgumentException ? e.Message : "Cannot read patch configuration.");
            return;
        }
        var enabled = Config.Bind("General", "Enabled", true, "Enable the KromaRec client integration.");
        Debug = Config.Bind("General", "Debug", true, "Log discovery and sanitized HTTP outcomes.");
        var backend = Config.Bind("Backend", "BaseUrl", "http://ns.rec.test:8080", "HTTPS discovery or isolated http://ns.rec.test:8080 for test accounts.");
        var match = Config.Bind("Backend", "MatchUrl", "", "Leave empty to follow the validated directory. Pin https://match.rec.test for local TLS services.");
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

        if (Settings.LocalHttp)
        {
            try
            {
                if (!ServiceDirectory.LocalHostsReady())
                {
                    Log.LogError("Local HTTP requires the isolated hosts mappings in config/local-hosts.example.");
                    return;
                }
            }
            catch (Exception error)
            {
                Log.LogError($"Cannot verify local hosts ({error.GetType().Name}).");
                return;
            }
            if (Settings.LocalTlsServices) Log.LogInfo("All 33 local services require HTTPS on port 443.");
            Log.LogWarning("Local HTTP discovery enabled. Use disposable test accounts only.");
        }
        harmony = new Harmony(Id);
        try
        {
            Patches.TicketAuth.Install(harmony);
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
        Log.LogInfo("KromaRec 0.6.0 hooks installed.");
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
