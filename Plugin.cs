using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecNetPlugin;

[BepInPlugin("net.kromarec.patch", "KromaRec-Patch", "0.7.6")]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log;

    public static ConfigEntry<string> AppIdRT { get; private set; }
    public static ConfigEntry<string> AppIdVoice { get; private set; }
    public static ConfigEntry<string> AppIdChat { get; private set; }
    public static ConfigEntry<string> ServerHostname { get; private set; }
    public static ConfigEntry<bool> EnableAdvancedSettings { get; private set; }
    public static ConfigEntry<string> PhotonHostname { get; private set; }
    public static ConfigEntry<int> PhotonPort { get; private set; }
    public static ConfigEntry<bool> Debug { get; private set; }
    public static ConfigEntry<bool> DisableTelemetry { get; private set; }
    internal static readonly PhotonTicketCache Tickets = new();
    internal static ClientSettings Settings { get; private set; }
    internal static ConfigEntry<string> Region { get; private set; }

    public override void Load()
    {
        Log = base.Log;
        if (System.IO.File.Exists(Config.ConfigFilePath))
            ClientSettings.CheckUnique(System.IO.File.ReadLines(Config.ConfigFilePath));

        AppIdRT = Config.Bind("Photon", "App Id Realtime", "7a6eafd9-8a49-47bd-98da-c743525a3e72", "Photon Realtime App ID");
        AppIdVoice = Config.Bind("Photon", "App Id Voice", "", "Photon Voice App ID");
        AppIdChat = Config.Bind("Photon", "App Id Chat", "", "Photon Chat App ID");
        EnableAdvancedSettings = Config.Bind("Advanced", "Enabled Advanced Settings", true, "Allows other fields below in the advanced section to be modified.");
        PhotonHostname = Config.Bind("Advanced", "Photon NameServer", "127.0.0.1", "Custom Photon NameServer");
        PhotonPort = Config.Bind("Advanced", "Photon NameServer Port", 5058, "Custom Photon NameServer Port (if 0, it will be default)");
        ServerHostname = Config.Bind("Server", "RecNet NameServer Host", "https://ns.rec.test", "Host for the RecNet NameServer.");
        Debug = Config.Bind("Advanced", "Debug", false, "Log Discovery verifier types, startup routes and telemetry hosts without payloads.");
        DisableTelemetry = Config.Bind("Analytics", "Disable Telemetry", true, "Best effort telemetry opt-out.");
        Region = Config.Bind("Photon", "Region", "eu", "Match the server region.");
        var local = Config.Bind("Server", "Allow Local HTTP", false, "Disposable local development only.");
        var discovery = Origin.Parse(ServerHostname.Value, local.Value);
        if (discovery.IdnHost == "ns.example.org") throw new ArgumentException("Set your actual discovery hostname.");
        if (!Guid.TryParseExact(AppIdRT.Value, "D", out var id) || id == Guid.Empty ||
            string.IsNullOrWhiteSpace(Region.Value) ||
            (EnableAdvancedSettings.Value && (Uri.CheckHostName(PhotonHostname.Value) == UriHostNameType.Unknown ||
             PhotonPort.Value is < 0 or > 65535)))
            throw new ArgumentException("Invalid Photon configuration.");

        Patches.UnityTelemetryPatch.Apply();
        Settings = new(discovery, PhotonHostname.Value, PhotonPort.Value == 0 ? 5058 : PhotonPort.Value,
            Region.Value, AppIdRT.Value);
        var harmony = Harmony.CreateAndPatchAll(typeof(Plugin).Assembly);
        if (EnableAdvancedSettings.Value)
            Patches.TicketAuth.Install(harmony);
        SceneManager.sceneLoaded += (Action<Scene, LoadSceneMode>)OnSceneLoaded;
        Log.LogInfo("RecNet constructor and factory hooks disabled. Native TLS unchanged.");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Patches.UnityTelemetryPatch.Apply();
    }
}
