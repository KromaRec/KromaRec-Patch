using System;
using System.Text;
using System.Text.Json;
using RecNetPlugin;
using UnityAnalytics = global::UnityEngine.Analytics.Analytics;
using Reporting = global::UnityEngine.Analytics.PerformanceReporting;

UnityAnalytics.enabled = UnityAnalytics.deviceStatsEnabled = Reporting.enabled = true;
RecNetPlugin.Patches.UnityTelemetryPatch.Apply();
Check(!UnityAnalytics.enabled && !UnityAnalytics.deviceStatsEnabled && UnityAnalytics.limitUserTracking &&
    !Reporting.enabled, "Unity opt-out despite Analytics namespace collision");

Reporting.Unavailable = true;
UnityAnalytics.enabled = true;
RecNetPlugin.Patches.UnityTelemetryPatch.Apply();
Check(!UnityAnalytics.enabled, "unavailable performance reporting isolated");
Reporting.Unavailable = false;
UnityAnalytics.enabled = true;
RecNetPlugin.Patches.UnityTelemetryPatch.RetryOnce();
Check(UnityAnalytics.enabled, "accepted preferences do not schedule retries");
UnityAnalytics.enabled = false;

Reporting.enabled = true;
Reporting.Decline = true;
RecNetPlugin.Patches.UnityTelemetryPatch.Apply();
Reporting.Decline = false;
RecNetPlugin.Patches.UnityTelemetryPatch.RetryOnce();
Check(!Reporting.enabled, "declined preference retried after startup");
Reporting.enabled = true;
RecNetPlugin.Patches.UnityTelemetryPatch.RetryOnce();
Check(Reporting.enabled, "retry only once");
Reporting.enabled = false;

const string App = "7a6eafd9-8a49-47bd-98da-c743525a3e72";
const long Now = 1700000000;
if (args.Length == 1 && args[0] == "--same-port-stdin")
{
    SamePortCheck.Run(App);
    return;
}
if (args.Length == 2 && args[0] == "--disposable-loopback-port")
{
    await Backend103Check.Run(int.Parse(args[1]));
    return;
}
var localSettings = ClientSettings.Parse("http://ns.rec.test:8080", "", "192.168.1.219", 5058, "eu", App);
ClientSettings.CheckUnique(new[] { "[Backend]", "# MatchUrl =", "MatchUrl =", "[Other]", "MatchUrl =" });
Invalid(() => ClientSettings.CheckUnique(new[] { "[Backend]", "MatchUrl = https://match.rec.test:8080", "[Backend]", "matchUrl =" }));
var localHosts = System.IO.File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "config/local-hosts.example"));
Check(ServiceDirectory.CheckHosts(localHosts), "complete isolated hosts");
Check(!ServiceDirectory.CheckHosts(localHosts[1..]), "missing name server");
Check(!ServiceDirectory.CheckHosts(new[] { "203.0.113.1 ns.rec.test" }), "public mapping");
var localMap = System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "config/local-services.json"));
Check(ServiceDirectory.Read(localMap, localSettings, out _) != null, "local service map");
Check(ServiceDirectory.Read(localMap.Replace("auth.rec.test", "attacker.example"), localSettings, out _) == null,
    "reject remote auth");
Invalid(() => ClientSettings.Parse("http://ns.example.org:8080", "", "192.168.1.219", 5058, "eu", App));
Invalid(() => ClientSettings.Parse("https://ns.rec.test", "http://match.rec.test:8080", "192.168.1.219", 5058, "eu", App));
var splitSettings = ClientSettings.Parse("http://ns.rec.test:8080", "https://match.rec.test", "192.168.1.219", 5058, "eu", App);
Check(ServiceDirectory.ReadBytes(new byte[] { 123,34,255,34,58,34,97,34,125 }, localSettings, out _) == null, "invalid UTF8");
var splitMap = args.Length == 1 && args[0] == "--tls-directory-stdin" ?
    Console.ReadLine() : System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "config/local-tls-services.json"));
var splitTrace = ServiceDirectory.Read(splitMap, splitSettings, out _);
Check(splitTrace?.Api.AbsoluteUri == "https://api.rec.test/" && splitTrace.Match == splitSettings.Match &&
      splitTrace.IsAccountChange(new Uri("https://auth.rec.test/connect/token")), "TLS service initialization");
Check(ServiceDirectory.Read(localMap, splitSettings, out _) == null &&
      ServiceDirectory.Read(splitMap, localSettings, out _)?.Api == splitTrace.Api &&
      ServiceDirectory.Read(splitMap.Replace("https://api.rec.test", "http://api.rec.test:8080"), splitSettings, out _) == null &&
      ServiceDirectory.Read(splitMap.Replace("https://api.rec.test", "https://api.invalid"), splitSettings, out _) == null,
      "strict directory pin, no downgrade or mixed map");
Invalid(() => ClientSettings.Parse("http://ns.rec.test:8080", "https://match.invalid", "192.168.1.219", 5058, "eu", App));
var settings = ClientSettings.Parse("https://ns.rec.test:8443", "https://match.rec.test",
    "127.0.0.1", 5058, "eu", App);

Check(settings.RewriteDiscovery(new Uri("https://NS.rec.net/v1/a%2Fb?x=%2B&x=b")) ==
      "https://ns.rec.test:8443/v1/a%2Fb?x=%2B&x=b", "preserves path/query and configured port");
Check(settings.RewriteDiscovery(new Uri("https://ns.rec.net.evil/")) == null &&
      settings.RewriteDiscovery(new Uri("https://a@ns.rec.net/")) == null, "exact discovery host");
Check(settings.IsMatchOrigin(new Uri("https://match.rec.test/player/connection-info")) &&
      !settings.IsMatchOrigin(new Uri("https://match.rec.test:8443/player/connection-info")) &&
      !settings.IsMatchOrigin(new Uri("http://match.rec.test/player/connection-info")), "exact match HTTPS origin");
Check(settings.IsNameServer("127.0.0.1:5058") && !settings.IsNameServer("127.0.0.1:5055"), "NameServer vs Master");
var types = typeof(GICDPFOMCGN).Assembly;
var (regular, once) = PhotonBindings.Resolve(types, typeof(ExitGames.Client.Photon.ConnectionProtocol));
Check(regular.Name == "IGAAMJJJFKB" && once.Name == "CADOCIIEJAD", "resolve both confirmed auth methods");
try
{
    PhotonBindings.Resolve(types, typeof(bool));
    throw new Exception("wrong Photon transport type accepted");
}
catch (MissingMemberException) { }
try
{
    PhotonBindings.Resolve(typeof(string).Assembly, typeof(ExitGames.Client.Photon.ConnectionProtocol));
    throw new Exception("missing obfuscated Photon types accepted");
}
catch (MissingMemberException) { }

foreach (var url in new[] { "http://ns.rec.test", "https://u@ns.rec.test", "https://ns.rec.test/path", "https://ns.rec.test/a/..", "https://ns.rec.test//",
                            "https://ns.rec.test/?key=value", "https://ns.rec.test/#fragment" })
    Invalid(() => ClientSettings.Parse(url, "https://match.rec.test", "127.0.0.1", 5058, "eu", App));
Invalid(() => ClientSettings.Parse("https://ns.rec.test", "https://match.rec.test", "::1", 5058, "eu", App));
Invalid(() => ClientSettings.Parse("https://ns.rec.test", "https://match.rec.test", "127.0.0.1", 0, "eu", App));
Invalid(() => ClientSettings.Parse("https://ns.rec.test", "https://match.rec.test", "127.0.0.1", 5058, "US", "bad"));

var cache = new PhotonTicketCache();
var jwt = Token(Now + 900);
var factory = new AuthFactory(typeof(AuthFixture));
var auth = (AuthFixture)factory.Create(new PhotonTicketCache.Credential("test.marker.only", "123", Now + 90));
Check(auth.Subject == "123" && auth.Query == "token=test.marker.only" && auth.Mode == AuthMode.Custom,
      "per-operation custom-auth object with subject, query and wire type");
var another = (AuthFixture)factory.Create(new PhotonTicketCache.Credential("next.marker.only", "456", Now + 90));
Check(another.Subject == "456" && auth.Query == "token=test.marker.only", "credentials isolated between peers");
try { new AuthFactory(typeof(AmbiguousAuth)); throw new Exception("ambiguous custom auth accepted"); }
catch (InvalidOperationException) { }
var first = cache.Invalidate();
Check(cache.Complete(first, Response(jwt), settings, Now), "valid ticket");
Check(cache.Get(Now).Parameter216 == "token=" + jwt && cache.Get(Now).Subject == "123", "custom auth parameter and subject");
Check(!cache.Get(Now).ToString().Contains(jwt), "credential formatting redacts ticket");
var added = 0;
cache.Get(Now).AddCustomParameter((key, value) =>
{
    Check(key == "token" && value == jwt, "SDK parameter receives a single raw JWT");
    added++;
});
Check(added == 1, "one custom parameter");
Check(cache.Get(Now + 895) == null, "expiry margin");
Check(cache.Get(Now) == null, "expired credential stays evicted after clock rollback");
Check(!cache.Complete(first, Response(jwt), settings, Now), "duplicate callback cannot revive expired credential");
var second = cache.Invalidate();
Check(!cache.Complete(first, Response(jwt), settings, Now) && cache.Get(Now) == null, "ignore stale login callback");
foreach (var body in new[] { "{", "{}", Response(Token(Now)), Response(Token(Now+900, "wrong")),
                             Response(Token(Now+900, sub: "00123")), Response(jwt, region: "asia"),
                             Response("a.b.c&token=bad"), Response(jwt, app: "wrong") })
    Check(!cache.Complete(second, body, settings, Now) && cache.Get(Now) == null, "reject bad ticket");
Check(cache.Complete(second, Response(jwt), settings, Now), "fresh callback accepted");
cache.Invalidate();
Check(cache.Get(Now) == null, "logout clears ticket");
// Simulate overlapping callbacks after a disconnect and an account switch.
var beforeReconnect = cache.Invalidate();
var afterReconnect = cache.Invalidate();
var reconnectJwt = Token(Now + 910, sub: "456");
Check(cache.Complete(afterReconnect, Response(reconnectJwt), settings, Now), "new connection-info accepted on reconnect");
Check(!cache.Complete(beforeReconnect, Response(jwt), settings, Now) && cache.Get(Now).Subject == "456",
      "late callback cannot replace the reconnect account");
Check(cache.Get(Now + 905) == null, "reconnect ticket also expires");
Check(!cache.Complete(cache.Invalidate(), Response(Token(long.MinValue)), settings, Now), "expired malformed lifetime");
var discovery = JsonSerializer.Serialize(new
{
    API = "https://api.rec.test", Auth = "https://auth.rec.test", Accounts = "https://accounts.rec.test",
    Matchmaking = "https://MATCH.rec.test:443/", Rooms = "https://rooms.rec.test", CDN = "https://cdn.rec.test",
    AI = "https://ai.rec.test",
    Cards = "https://cards.rec.test",
    Chat = "https://chat.rec.test",
    Clubs = "https://clubs.rec.test",
    CMS = "https://cms.rec.test",
    Commerce = "https://commerce.rec.test",
    Data = "https://data.rec.test",
    Discovery = "https://discovery.rec.test",
    Econ = "https://econ.rec.test",
    Geo = "https://geo.rec.test",
    Images = "https://img.rec.test",
    Leaderboard = "https://leaderboard.rec.test",
    Link = "https://link.rec.test",
    Lists = "https://lists.rec.test",
    Moderation = "https://moderation.rec.test",
    PlatformNotifications = "https://platformnotifications.rec.test",
    RoomComments = "https://roomcomments.rec.test",
    RoomieIntegrations = "https://roomieintegrations.rec.test",
    Storage = "https://storage.rec.test",
    Strings = "https://strings.rec.test",
    StringsCDN = "https://strings-cdn.rec.test",
    Studio = "https://studio.rec.test",
    Thorn = "https://thorn.rec.test",
    Videos = "https://videos.rec.test",
    WWW = "https://www.rec.test",
    Notifications = "https://notify.rec.test", PlayerSettings = "https://playersettings.rec.test"
});
Check(ServiceDirectory.Read(discovery.Replace("https://auth.rec.test", "https://API.rec.test:443/"), settings, out _) == null,
    "reject shared OAuth and API authority");
Check(ServiceDirectory.Read(discovery.Replace("https://cdn.rec.test", settings.Discovery.AbsoluteUri), settings, out _) == null,
    "reject service collision with discovery");
Check(ServiceDirectory.Read(discovery.Replace("\"Geo\"", "\"Extra\""), settings, out _) == null, "reject missing Geo service");
var trace = ServiceDirectory.Read(discovery, settings, out var outcome);
Check(trace != null && outcome == "service origins accepted", "discovery map and normalized MatchUrl");
var automatic = ClientSettings.Parse("https://ns.rec.test:8443", "", "127.0.0.1", 5058, "eu", App);
var directory = ServiceDirectory.Read(discovery.Replace(":443/", ":444/"), automatic, out outcome);
var advertised = new Uri("https://match.rec.test:444/player/connection-info");
Check(directory != null && !automatic.IsMatchOrigin(advertised) &&
      automatic.IsMatchOrigin(advertised, directory.Match) &&
      !automatic.IsMatchOrigin(new Uri("https://match.rec.test/"), directory.Match) &&
      !settings.IsMatchOrigin(advertised, directory.Match), "match discovery, port and explicit override");
Check(trace.IsAccountChange(new Uri("https://auth.rec.test/connect/token")) &&
      !trace.IsAccountChange(new Uri("https://unrelated.test/connect/token")) &&
      !trace.IsAccountChange(new Uri("http://auth.rec.test/connect/token")), "only the discovered HTTPS auth origin");
Check(ServiceDirectory.Read(discovery.Replace(":443/", ":444/"), settings, out outcome) == null &&
      outcome == "MatchUrl differs from discovery", "mismatched MatchUrl");
Check(ServiceDirectory.Read(discovery.Replace("https://cdn", "http://cdn"), settings, out outcome) == null &&
      ServiceDirectory.Read("[]", settings, out outcome) == null, "reject insecure or malformed discovery");
// Execute production prefixes against managed game-API fixtures.
Plugin.Settings = automatic;
var prefix = typeof(RecNetPlugin.Patches.SendRequestPatch).GetMethod("Prefix",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
Plugin.Settings = localSettings;
var pinnedHttp = ClientSettings.Parse("http://ns.rec.test:8080", "http://match.rec.test:8080", "192.168.1.219", 5058, "eu", App);
Check(ServiceDirectory.Read(splitMap, pinnedHttp, out _) == null, "honor explicit HTTP match");
Check(ServiceDirectory.Read(splitMap.Replace("https://auth.rec.test", "http://auth.rec.test:8080"), localSettings, out _) == null,
    "auto selection rejects one mixed origin");
Check(ServiceDirectory.Read(localMap.Replace("http://api.rec.test:8080", "https://api.rec.test"), localSettings, out _) == null,
    "reject partial service upgrade");
Check(ServiceDirectory.Read(null, localSettings, out _) == null &&
    ServiceDirectory.Read(splitMap.Replace("\"https://api.rec.test\"", "null"), localSettings, out _) == null, "reject null directory or API");

bool initialized = false;
var splitRequest = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
    Callback = (_, response) => {
        using var doc = JsonDocument.Parse(response.DataAsText);
        var api = doc.RootElement.GetProperty("API").GetString();
        foreach (var route in new[] { "api/gamesight/event", "api/gameconfigs/v1/all", "api/config/v1/amplitude" })
        {
            var arg = new Il2CppSystem.Uri(new Uri(new Uri(api), route).AbsoluteUri);
            Check(arg.Scheme == "https" && arg.Host == "api.rec.test" && arg.Port == 443 &&
                arg.AbsolutePath == "/" + route, "startup arguments from forwarded directory");
        }
        initialized = System.Linq.Enumerable.Count(doc.RootElement.EnumerateObject()) == 33;
    } };
prefix.Invoke(null, new object[] { splitRequest });
Il2CppSystem.Uri.RejectApiHttp = true;
try { splitRequest.Callback(splitRequest, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = splitMap }); }
finally { Il2CppSystem.Uri.RejectApiHttp = false; }
bool refused = false;
var downgrade = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
    Callback = (_, response) => refused = response == null };
prefix.Invoke(null, new object[] { downgrade });
downgrade.Callback(downgrade, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = localMap });
Check(refused, "block service downgrade until reset");
Check(initialized && splitRequest.Uri.AbsoluteUri == "http://ns.rec.test:8080/", "HTTP directory and actual HTTPS origins before callback");
RecNetPlugin.Patches.SendRequestPatch.Reset();
Plugin.Settings = localSettings;
bool rejected = false;
var badLocal = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
    Callback = (_, response) => rejected = response == null };
prefix.Invoke(null, new object[] { badLocal });
badLocal.Callback(badLocal, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = "{}" });
Check(rejected, "invalid local directory hidden from game callback");
var getPath = "api/gameconfigs/v1/all";
var getRelative = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri(getPath) };
prefix.Invoke(null, new object[] { getRelative });
Check(!getRelative.Uri.IsAbsoluteUri, "no routing before accepted directory");
Plugin.Debug.Value = true;
var localDiscovery = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/") };
prefix.Invoke(null, new object[] { localDiscovery });
localDiscovery.Callback(localDiscovery, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = localMap });
Check(localDiscovery.Uri.AbsoluteUri == "http://ns.rec.test:8080/", "discovery port");
foreach (var path in new[] { getPath, "api/config/v1/amplitude", "api/gamesight/event" })
{
    var req = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri(path + "?a=%2B&b=x%2Fy"),
        MethodType = path.Contains("gamesight") ? BestHTTP.HTTPMethods.Post : BestHTTP.HTTPMethods.Get };
    prefix.Invoke(null, new object[] { req });
    Check(!req.Uri.IsAbsoluteUri && req.MaxRedirects == 5, "unowned relative requests remain untouched");
}
// Untrusted input must never select an API target by path alone.
var entries = JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string,string>>(localMap);
Check(entries.Count == 33, "expected 33 service origins");
foreach (var entry in entries)
{
    var altered = new System.Collections.Generic.Dictionary<string,string>(entries);
    altered.Remove(entry.Key);
    Check(ServiceDirectory.Read(JsonSerializer.Serialize(altered), localSettings, out _) == null, "reject every missing service");
    altered[entry.Key] = entry.Value.Replace(":8080", ":8081");
    Check(ServiceDirectory.Read(JsonSerializer.Serialize(altered), localSettings, out _) == null, "reject every wrong local port");
}
Check(ServiceDirectory.Read(localMap + "{}", localSettings, out _) == null, "reject trailing JSON");
Check(ServiceDirectory.Read("{\"API\":\"http://api.rec.test:8080\"," + localMap[1..], localSettings, out _) == null, "reject duplicate API");
// The game's callback must receive the original object before any text access.
var raw = new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = localMap };
int thread = Environment.CurrentManagedThreadId;
int handoffs = 0;
var probe = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
    Callback = (_, response) => {
        Check(ReferenceEquals(response, raw) && response.Decodes == 0 &&
              thread == Environment.CurrentManagedThreadId, "same-thread untouched response");
        Check(response.DataAsText == localMap, "original directory bytes");
        ++handoffs;
    } };
prefix.Invoke(null, new object[] { probe });
probe.Callback(probe, raw);
probe.Callback(probe, raw);
Check(handoffs == 1, "single original directory callback");
foreach (int code in new[] { 302, 401, 403, 503 })
{
    var failure = new BestHTTP.HTTPResponse { StatusCode = code, DataAsText = "error" };
    int called = 0;
    var requestError = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
        Callback = (_, r) => { Check(code == 302 ? r == null : ReferenceEquals(r, failure), "HTTP error identity"); called++; } };
    prefix.Invoke(null, new object[] { requestError });
    requestError.Callback(requestError, failure);
    Check(called == 1 && failure.Decodes == 0, "HTTP error preserved without body inspection");
}
Check(ServiceDirectory.ReadBytes(Encoding.UTF8.GetBytes("\uFEFF" + localMap), localSettings, out _) != null &&
      ServiceDirectory.ReadBytes(new byte[ServiceDirectory.MaxBytes + 1], localSettings, out _) == null,
      "BOM and byte limit");
Plugin.Debug.Value = false;
var customApi = ServiceDirectory.Read(discovery.Replace("https://api.rec.test", "https://api.rec.test:8443"), settings, out _);
Check(customApi.Api.Port == 8443, "custom HTTPS port");
Check(ServiceDirectory.Read(localMap.Replace("\"API\"", "\"Other\""), localSettings, out _) == null,
    "reject missing local API");
Check(ServiceDirectory.Read(discovery.Replace("\"API\"", "\"Other\""), settings, out var missing) == null &&
    missing == "missing service API", "identify missing required key");
RecNetPlugin.Patches.SendRequestPatch.Reset();
Plugin.Settings = automatic;
int callbacks = 0;
BestHTTP.HTTPRequest Start(string url, BestHTTP.HTTPMethods method = BestHTTP.HTTPMethods.Get)
{
    var request = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri(url), MethodType = method,
        Callback = (_, _) => callbacks++ };
    prefix.Invoke(null, new object[] { request });
    return request;
}
var settingsHook = typeof(RecNetPlugin.Patches.PhotonPatches).GetMethod("Postfix",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
var appSettings = new Photon.Realtime.AppSettings();
settingsHook.Invoke(null, new object[] { appSettings });
Check(appSettings.UseNameServer && appSettings.Server == automatic.NameServer && appSettings.Port == automatic.NamePort &&
      appSettings.FixedRegion == automatic.Region && appSettings.AppIdRealtime == App &&
      appSettings.Protocol == ExitGames.Client.Photon.ConnectionProtocol.Udp, "reference AppSettings postfix");
var early = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/?v=1") };
prefix.Invoke(null, new object[] { early });
Check(early.Uri.AbsoluteUri == automatic.Discovery.AbsoluteUri + "?v=1" &&
      early.Callback != null && early.MaxRedirects == 0 && early.DisableCache,
      "single dispatch redirects and installs the observer");
int failures = 0;
var failed = new BestHTTP.HTTPRequest { Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
    Callback = (_, _) => failures++ };
prefix.Invoke(null, new object[] { failed });
failed.Callback(failed, null);
failed.Callback(failed, null);
Check(failures == 1, "transport cancellation forwarded once");
var lookup = Start("https://ns.rec.net/");
var currentLookup = Start("https://ns.rec.net/");
Check(lookup.Uri.AbsoluteUri == automatic.Discovery.AbsoluteUri && lookup.MaxRedirects == 0, "native request adapter rewrite");
currentLookup.Callback(currentLookup, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery });
var staleMap = new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = "{}" };
lookup.Callback(lookup, staleMap);
Check(staleMap.Decodes == 0, "superseded directory skipped before decoding");
var request = Start("https://match.rec.test/player/connection-info");
var ticketBody = Response(Token(DateTimeOffset.UtcNow.ToUnixTimeSeconds()+900));
request.Callback(request, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(callbacks == 3 && request.DisableCache && request.MaxRedirects == 0, "preserved callbacks after discovery race");
var authPrefix = typeof(RecNetPlugin.Patches.TicketAuth).GetMethod("BeforeAuthenticate",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
var peer = new ExitGames.Client.Photon.PhotonPeer { ServerAddress = "127.0.0.1:5058" };
object[] call = { peer, App, null, true };
bool Allow() => (bool)authPrefix.Invoke(null, call);
Check(!Allow() && call[2] == null, "unencrypted NameServer refused");
peer.IsEncryptionAvailable = true;
Check(Allow() && ((LCBFGLBDFHG)call[2]).Parameters.StartsWith("token=") &&
    ((LCBFGLBDFHG)call[2]).User == "123", "ticket wired into encrypted NameServer arguments");
call[2] = null;
peer.ServerAddress = "127.0.0.1:5055";
Check(Allow() && call[2] == null, "Master uses original SDK handoff");
peer.ServerAddress = "127.0.0.1:5058";
var pending = Start("https://match.rec.test/player/connection-info");
var logout = Start("https://match.rec.test/player/logout", BestHTTP.HTTPMethods.Post);
var staleBody = new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody };
pending.Callback(pending, staleBody);
Check(staleBody.Decodes == 0, "logout skips old ticket before decoding");
Check(!Allow() && call[2] == null && callbacks == 4, "late response after logout refused");
var duringLogout = Start("https://match.rec.test/player/connection-info");
duringLogout.Callback(duringLogout, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "a request started during logout cannot re-arm admission");
var refresh = Start("https://auth.rec.test/connect/token", BestHTTP.HTTPMethods.Post);
logout.Callback(logout, null);
var overlapping = Start("https://match.rec.test/player/connection-info");
refresh.Callback(refresh, new BestHTTP.HTTPResponse { StatusCode = 400 });
overlapping.Callback(overlapping, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "overlapping changes remain isolated on failure");
var oversized = Start("https://match.rec.test/player/connection-info");
var huge = new BestHTTP.HTTPResponse { StatusCode = 200, Data = new byte[PhotonTicketCache.MaxBytes + 1] };
oversized.Callback(oversized, huge);
Check(huge.Decodes == 0 && !Allow(), "oversized response skipped before decoding");
void ReceiveFresh()
{
    var fresh = Start("https://match.rec.test/player/connection-info");
    fresh.Callback(fresh, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
    Check(Allow(), "fresh ticket admitted after transitions complete");
}
ReceiveFresh();
using (var began = new System.Threading.ManualResetEventSlim())
using (var resume = new System.Threading.ManualResetEventSlim())
{
    LCBFGLBDFHG.Observer = _ => { began.Set(); if (!resume.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException(); };
    call[2] = null;
    var inFlight = System.Threading.Tasks.Task.Run(Allow);
    try
    {
        Check(began.Wait(TimeSpan.FromSeconds(5)), "auth factory entered");
        var signout = Start("https://match.rec.test/player/logout", BestHTTP.HTTPMethods.Post);
        signout.Callback(signout, null);
    }
    finally { resume.Set(); }
    Check(!inFlight.GetAwaiter().GetResult() && call[2] == null, "invalidation during native object construction");
    LCBFGLBDFHG.Observer = null;
}
ReceiveFresh();
var broken = new BestHTTP.HTTPRequest {
    Uri = new Il2CppSystem.Uri("https://ns.rec.net/"),
    Callback = (_, r) => {
        Check(r != null, "original directory delivered");
        ReceiveFresh();
        throw new InvalidOperationException("fixture initialization failure");
    }
};
prefix.Invoke(null, new object[] { broken });
bool propagated = false;
try { broken.Callback(broken, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery }); }
catch (InvalidOperationException failure) when (failure.Message == "fixture initialization failure") { propagated = true; }
Check(propagated && !Allow(), "failed native callback revokes synchronously acquired ticket");
var quarantined = Start("https://match.rec.test/player/connection-info");
quarantined.Callback(quarantined, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "failed native callback requires fresh discovery");
var clean = Start("https://ns.rec.net/");
clean.Callback(clean, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery });
ReceiveFresh();
var change = Start("https://auth.rec.test/account/me/changepassword", BestHTTP.HTTPMethods.Post);
Check(!Allow() && change.MaxRedirects == 0, "password rotation clears ticket");
change.Callback(change, null);
var rediscovery = Start("https://ns.rec.net/");
var rotating = Start("https://auth.rec.test/connect/token", BestHTTP.HTTPMethods.Post);
rediscovery.Callback(rediscovery, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery });
var blocked = Start("https://match.rec.test/player/connection-info");
rotating.Callback(rotating, null);
blocked.Callback(blocked, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "refresh during rediscovery cannot revive a stale session");
ReceiveFresh();
Plugin.Settings = settings;
var invalidMap = Start("https://ns.rec.net/");
invalidMap.Callback(invalidMap, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = "{}" });
var pinned = Start("https://match.rec.test/player/connection-info");
pinned.Callback(pinned, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "explicit match pin cannot override rejected discovery");
var oldSession = Start("https://auth.rec.test/connect/token", BestHTTP.HTTPMethods.Post);
var oldDiscovery = Start("https://ns.rec.net/");
RecNetPlugin.Patches.SendRequestPatch.Reset();
oldDiscovery.Callback(oldDiscovery, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery });
var beforeReload = Start("https://match.rec.test/player/connection-info");
beforeReload.Callback(beforeReload, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "reset rejects old directory");
var reload = Start("https://ns.rec.net/");
reload.Callback(reload, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery });
int beforeDuplicate = callbacks;
reload.Callback(reload, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = "{}" });
Check(callbacks == beforeDuplicate, "discovery completion is single use");
var currentSession = Start("https://auth.rec.test/connect/token", BestHTTP.HTTPMethods.Post);
oldSession.Callback(oldSession, null);
var barred = Start("https://match.rec.test/player/connection-info");
barred.Callback(barred, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "old lifetime cannot release a new session barrier");
currentSession.Callback(currentSession, null);
ReceiveFresh();
var denied = Start("https://match.rec.test/player/connection-info");
denied.Callback(denied, new BestHTTP.HTTPResponse { StatusCode = 401 });
denied.Callback(denied, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "duplicate success after denial cannot arm a ticket");
ReceiveFresh();
Il2CppInterop.Runtime.DelegateSupport.FailConversion = true;
var noCapture = Start("https://match.rec.test/player/connection-info");
noCapture.Callback(noCapture, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "failed ticket observer invalidates prior credential");
var unavailable = Start("https://auth.rec.test/connect/token", BestHTTP.HTTPMethods.Post);
Il2CppInterop.Runtime.DelegateSupport.FailConversion = false;
unavailable.Callback(unavailable, null);
var unsafeTicket = Start("https://match.rec.test/player/connection-info");
unsafeTicket.Callback(unsafeTicket, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody });
Check(!Allow(), "failed observer requires rediscovery");
var recovered = Start("https://ns.rec.net/");
recovered.Callback(recovered, new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = discovery });
ReceiveFresh();
var duplicate = Start("https://match.rec.test/player/connection-info");
var received = new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody };
var oldCount = callbacks;
System.Threading.Tasks.Parallel.For(0, 32, _ => duplicate.Callback(duplicate, received));
Check(received.Decodes == 1 && callbacks == oldCount + 1 && Allow(), "concurrent duplicate completion");
peer.ServerAddress = "127.0.0.1:5056";
call[2] = null;
Check(Allow() && call[2] == null, "Game preserves server handoff");
if (args.Length == 1 && args[0] == "--measure-stale")
{
    const int count = 10000;
    var watch = new System.Diagnostics.Stopwatch();
    var batch = new BestHTTP.HTTPRequest[count];
    var body = new BestHTTP.HTTPResponse { StatusCode = 200, DataAsText = ticketBody };
    for (int pass = 0; pass < 6; pass++)
    {
        for (int i = 0; i < count; i++) batch[i] = Start("https://match.rec.test/player/connection-info");
        Plugin.Tickets.Invalidate();
        int decodes = body.Decodes;
        int startCount = callbacks;
        long baseline = GC.GetAllocatedBytesForCurrentThread();
        watch.Restart();
        foreach (var item in batch) item.Callback(item, body);
        watch.Stop();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - baseline;
        Check(callbacks == startCount + count && Plugin.Tickets.Get(Now) == null, "stale batch remains inert");
        if (pass > 0)
            Console.WriteLine($"stale {count} {body.Decodes - decodes} {watch.Elapsed.TotalMilliseconds:F3} {allocated}");
    }
}
if (args.Length == 1 && args[0] == "--measure-cache")
{
    var watch = new System.Diagnostics.Stopwatch();
    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    for (int i = 0; i < 10000; i++) Plugin.Tickets.Get(now);
    long baseline = GC.GetAllocatedBytesForCurrentThread();
    watch.Start();
    for (int i = 0; i < 1000000; i++)
        if (Plugin.Tickets.Get(now) == null) throw new Exception("benchmark cache miss");
    watch.Stop();
    var allocated = GC.GetAllocatedBytesForCurrentThread() - baseline;
    Console.WriteLine($"1000000 reads: {watch.Elapsed.TotalMilliseconds:F2} ms, {allocated} bytes");
}
Console.WriteLine("PASS: Photon binding discovery, custom auth, config, routing, discovery, and ticket expiry/reconnect.");

static void Check(bool pass, string test)
{
    if (!pass) throw new Exception(test);
}

static void Invalid(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new Exception("invalid configuration accepted");
}

static string Base64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
    .TrimEnd('=').Replace('+', '-').Replace('/', '_');

static string Token(long expires, string aud = App, string sub = "123") =>
    Base64("{\"alg\":\"HS256\"}") + "." + Base64(JsonSerializer.Serialize(new
        System.Collections.Generic.Dictionary<string, object>
        { ["sub"] = sub, ["aud"] = aud, ["exp"] = expires, ["rn.env"] = "prod", ["kromarec_use"] = "photon-realtime" }))
    + "." + Base64("test-signature");

static string Response(string jwt, string region = "eu", string app = App) => JsonSerializer.Serialize(new
    { success = true, value = new { photonAuthToken = jwt, photonRealtimeAppId = app, photonRegion = region } });
