using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using RecNetPlugin;

internal static class Backend103Check
{
    // Only use with a disposable localhost backend allowing signup.
    internal static async Task Run(int port)
    {
        const string app = "7a6eafd9-8a49-47bd-98da-c743525a3e72";
        var settings = ClientSettings.Parse("https://ns.rec.test", "https://match.rec.test",
            "127.0.0.1", 5058, "eu", app);
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
        client.BaseAddress = new Uri($"http://127.0.0.1:{port}");
        async Task<string> Fetch(string host, string path, HttpMethod method, string bearer = null,
                                 Dictionary<string, string> form = null, HttpStatusCode expected = HttpStatusCode.OK)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Host = host + ".rec.test";
            if (bearer != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
            if (form != null) request.Content = new FormUrlEncodedContent(form);
            using var reply = await client.SendAsync(request);
            if (reply.StatusCode != expected) throw new Exception($"Backend {host} HTTP {(int)reply.StatusCode}");
            return await reply.Content.ReadAsStringAsync();
        }

        var map = await Fetch("ns", "/", HttpMethod.Get);
        if (map.Contains("http://auth.rec.test:8080"))
            settings = ClientSettings.Parse("http://ns.rec.test:8080", "", "127.0.0.1", 5058, "eu", app);
        var trace = ServiceDirectory.Read(map, settings, out var status);
        if (trace == null || !trace.IsAccountChange(new Uri(trace.Auth, "/connect/token")))
            throw new Exception(status);
        var signup = new Dictionary<string, string> {
            ["grant_type"] = "create_account", ["password"] = Guid.NewGuid().ToString("N"), ["ver"] = "20230414"
        };
        using var auth = JsonDocument.Parse(await Fetch("auth", "/connect/token", HttpMethod.Post, form: signup));
        var bearer = auth.RootElement.GetProperty("access_token").GetString();
        using var profile = JsonDocument.Parse(await Fetch("accounts", "/account/me", HttpMethod.Get, bearer));
        var player = profile.RootElement.GetProperty("accountId").GetInt64();
        var info = await Fetch("match", PhotonTicketCache.ConnectionInfo, HttpMethod.Get, bearer);
        var cache = new PhotonTicketCache();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (!cache.Complete(cache.Invalidate(), info, settings, now) ||
            cache.Get(now)?.Subject != player.ToString(System.Globalization.CultureInfo.InvariantCulture))
            throw new Exception("Backend ticket failed client parsing or identity check");
        var renewal = new Dictionary<string, string> {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = auth.RootElement.GetProperty("refresh_token").GetString(),
            ["ver"] = "20230414"
        };
        cache.Invalidate();
        using var refreshed = JsonDocument.Parse(await Fetch("auth", "/connect/token", HttpMethod.Post, form: renewal));
        var renewedBearer = refreshed.RootElement.GetProperty("access_token").GetString();
        var renewedInfo = await Fetch("match", PhotonTicketCache.ConnectionInfo, HttpMethod.Get, renewedBearer);
        if (!cache.Complete(cache.Invalidate(), renewedInfo, settings, now) ||
            cache.Get(now)?.Subject != player.ToString(System.Globalization.CultureInfo.InvariantCulture))
            throw new Exception("Fresh connection-info after session refresh was rejected");
        Plugin.Settings = settings;
        var hook = typeof(RecNetPlugin.Patches.SendRequestPatch).GetMethod("Prefix",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var discoveryRequest = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/") };
        hook.Invoke(null, new object[] { discoveryRequest });
        discoveryRequest.Callback(discoveryRequest, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = map });
        var native = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri(new Uri(trace.Match, PhotonTicketCache.ConnectionInfo).AbsoluteUri) };
        hook.Invoke(null, new object[] { native });
        native.Callback(native, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = renewedInfo });
        var peer = new ExitGames.Client.Photon.PhotonPeer { ServerAddress = "127.0.0.1:5058", IsEncryptionAvailable = true };
        object[] arguments = { peer, app, null, false };
        var beforeAuth = typeof(RecNetPlugin.Patches.TicketAuth).GetMethod("BeforeAuthenticate",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        if (!(bool)beforeAuth.Invoke(null, arguments) || arguments[2] is not LCBFGLBDFHG value ||
            value.User != cache.Get(now).Subject || value.Parameters != cache.Get(now).Parameter216 || value.Mode != AuthMode.Custom)
            throw new Exception("Live connection-info did not reach the managed Photon adapter.");
        var change = new BestHTTP.HTTPRequest {
            Uri = new Il2CppSystem.Uri(new Uri(trace.Auth, "/account/me/changepassword").AbsoluteUri),
            MethodType = BestHTTP.HTTPMethods.Post
        };
        hook.Invoke(null, new object[] { change });
        using var changed = JsonDocument.Parse(await Fetch("auth", "/account/me/changepassword",
            HttpMethod.Post, renewedBearer, new() {
                ["oldPassword"] = signup["password"], ["newPassword"] = Guid.NewGuid().ToString("N")
            }));
        if (!changed.RootElement.GetProperty("success").GetBoolean() || Plugin.Tickets.Get(now) != null)
            throw new Exception("Password change did not invalidate the client ticket");
        change.Callback(change, new BestHTTP.HTTPResponse { StatusCode = 200 });
        await Fetch("match", PhotonTicketCache.ConnectionInfo, HttpMethod.Get, renewedBearer,
            expected: HttpStatusCode.Unauthorized);
        // Switch accounts and consume the real second profile and ticket on the same adapter.
        var switchRequest = new BestHTTP.HTTPRequest {
            Uri = new Il2CppSystem.Uri(new Uri(trace.Auth, "/connect/token").AbsoluteUri),
            MethodType = BestHTTP.HTTPMethods.Post
        };
        hook.Invoke(null, new object[] { switchRequest });
        signup["password"] = Guid.NewGuid().ToString("N");
        using var second = JsonDocument.Parse(await Fetch("auth", "/connect/token", HttpMethod.Post, form: signup));
        switchRequest.Callback(switchRequest, new BestHTTP.HTTPResponse { StatusCode = 200 });
        var nextBearer = second.RootElement.GetProperty("access_token").GetString();
        using var secondProfile = JsonDocument.Parse(await Fetch("accounts", "/account/me", HttpMethod.Get, nextBearer));
        var nextPlayer = secondProfile.RootElement.GetProperty("accountId").GetInt64();
        var nextRequest = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri(new Uri(trace.Match, PhotonTicketCache.ConnectionInfo).AbsoluteUri) };
        hook.Invoke(null, new object[] { nextRequest });
        nextRequest.Callback(nextRequest, new BestHTTP.HTTPResponse {
            StatusCode = 200, DataAsText = await Fetch("match", PhotonTicketCache.ConnectionInfo, HttpMethod.Get, nextBearer)
        });
        arguments[2] = null;
        if (nextPlayer == player || !(bool)beforeAuth.Invoke(null, arguments) ||
            arguments[2] is not LCBFGLBDFHG nextAuth ||
            nextAuth.User != nextPlayer.ToString(System.Globalization.CultureInfo.InvariantCulture))
            throw new Exception("Account switch retained the previous player or lost the new ticket.");
        Console.WriteLine("PASS: account switch updates the encrypted NameServer argument.");
        Console.WriteLine("PASS: real backend directory, local signup, profile and connection-info accepted by managed client logic.");
    }
}
