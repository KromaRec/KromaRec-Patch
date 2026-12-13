using System;
using System.Text.Json;
using System.Reflection;
using RecNetPlugin;
using RecNetPlugin.Patches;
using BestHTTP;

internal static class SamePortCheck
{
    internal static void Run(string app)
    {
        Plugin.Settings = ClientSettings.Parse("https://ns.rec.test:8080", "https://match.rec.test:8080",
            "192.168.1.219", 5058, "eu", app);
        var hook = typeof(SendRequestPatch).GetMethod("Prefix", BindingFlags.NonPublic | BindingFlags.Static);
        var reply = new HTTPResponse { StatusCode = 200, DataAsText = Console.ReadLine() };
        bool called = false;
        var req = new HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/") };
        req.Callback = (request, response) => {
            if (request != req || response != reply || response.Decodes != 0 || called)
                throw new Exception("Unexpected discovery callback state");
            called = true;
            using var json = JsonDocument.Parse(response.DataAsText);
            var api = new Uri(json.RootElement.GetProperty("API").GetString());
            foreach (var route in new[] { "api/gamesight/event", "api/gameconfigs/v1/all", "api/config/v1/amplitude" })
            {
                var startup = new HTTPRequest {
                    Uri = new Il2CppSystem.Uri(new Uri(api, route).AbsoluteUri),
                    MethodType = route.EndsWith("/event") ? HTTPMethods.Post : HTTPMethods.Get
                };
                DiscoveryPatch.Prefix(startup);
                hook.Invoke(null, new object[] { startup });
                if (startup.Uri.AbsoluteUri != "https://api.rec.test:8080/" + route)
                    throw new Exception("Startup authority or path changed");
                Console.WriteLine($"ROUTE {startup.MethodType.ToString().ToUpperInvariant()} {startup.Uri.AbsoluteUri}");
            }
        };
        DiscoveryPatch.Prefix(req);
        hook.Invoke(null, new object[] { req });
        if (req.Uri.AbsoluteUri != "https://ns.rec.test:8080/" || req.MaxRedirects != 0)
            throw new Exception("Discovery was not routed to the configured HTTPS listener");
        req.Callback(req, reply);
        if (!called) throw new Exception("Missing discovery callback");
    }
}
