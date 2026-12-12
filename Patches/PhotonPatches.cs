using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Realtime;

namespace RecNetPlugin.Patches;

/**
    Patches Photon to use the App IDs and server hostname/port specified in the plugin config.
 */
// Obfuscated names shift every game build. Re-resolve by signature: the target is the only
// instance, 0-param method returning Photon.Realtime.AppSettings in Assembly-CSharp.
// 20230414 build: HPEENKELKDJ.MGKINLFMJLB (was LEALBOODIEE.GBNKOFMAJPA, was GPFPFDBGCEK.AMOHMPKKGHL).
[HarmonyPatch(typeof(HPEENKELKDJ), "MGKINLFMJLB", new System.Type[0])]
public class PhotonPatches
{
    [HarmonyPostfix]
    private static void Postfix(ref AppSettings __result)
    {
        UnityTelemetryPatch.RetryOnce();
        if (__result != null)
        {
            var settings = Plugin.Settings;
            __result.AppIdRealtime = settings.AppId;
            __result.FixedRegion = settings.Region;
            __result.UseNameServer = true;
            __result.Protocol = ConnectionProtocol.Udp;
            __result.Server = settings.NameServer;
            __result.Port = settings.NamePort;
        }
    }
}
