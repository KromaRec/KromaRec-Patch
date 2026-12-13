using System;
using BestHTTP;
using HarmonyLib;


namespace RecNetPlugin.Patches;

/**
    Intercept a variety of HTTP requests and rewrite them to point to our own custom server.
 */
public class SendRequestPatch
{
    // Official name server host to redirect away from, swapped for the custom server.
    private const string OfficialNameServer = "ns.rec.net";

    [HarmonyPatch(typeof(HTTPManager), "SendRequest", new Type[] { typeof(HTTPRequest) })]
    public class ConnectToRecNetPatch
    {
        private static void Prefix(ref HTTPRequest request)
        {
            if (!string.Equals(request.Uri.Host, OfficialNameServer, StringComparison.OrdinalIgnoreCase))
                return;

            var origin = Plugin.Discovery;
            var builder = new Il2CppSystem.UriBuilder(request.Uri)
            {
                Scheme = origin.Scheme,
                Host = origin.Host,
                Port = origin.Port
            };
            request.Uri = builder.Uri;
            if (Plugin.Debug.Value)
                Plugin.Log.LogInfo($"[HTTP] discovery -> {origin.Host}");
        }
    }
}
