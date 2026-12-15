using System;
using ExitGames.Client.Photon;
using HarmonyLib;

namespace RecNetPlugin.Patches;

internal static class TicketAuth
{
    private static readonly Lazy<AuthFactory> Factory = new(() => new AuthFactory(typeof(LCBFGLBDFHG)));

    internal static void Install(Harmony harmony)
    {
        var (regular, once) = PhotonBindings.Resolve(typeof(LCBFGLBDFHG).Assembly, typeof(ConnectionProtocol));
        var prefix = new HarmonyMethod(typeof(TicketAuth), nameof(BeforeAuthenticate));
        harmony.Patch(regular, prefix: prefix);
        harmony.Patch(once, prefix: prefix);
    }

    private static bool BeforeAuthenticate(PhotonPeer __instance, string __0, ref LCBFGLBDFHG __2, ref bool __result)
    {
        var settings = Plugin.Settings;
        // Master/Game consume the server-issued handoff using the original SDK operation.
        if (!settings.IsNameServer(__instance.ServerAddress)) return true;
        __result = false;
        if (__0 != settings.AppId || !__instance.IsEncryptionAvailable) return false;
        var credential = Plugin.Tickets.Get(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        if (credential == null) return false;
        try
        {
            var auth = (LCBFGLBDFHG)Factory.Value.Create(credential);
            if (!ReferenceEquals(credential, Plugin.Tickets.Get(DateTimeOffset.UtcNow.ToUnixTimeSeconds())))
                return false;
            __2 = auth;
            return true;
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"Photon authentication binding failed ({e.GetType().Name}).");
            return false;
        }
    }
}
