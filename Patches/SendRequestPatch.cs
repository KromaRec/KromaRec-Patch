using System;
using System.Threading;
using BestHTTP;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace RecNetPlugin.Patches;

// RecFlare's public entry runs before BestHTTP prepares the connection.
// Only the shared implementation wraps callbacks and advances session state.
[HarmonyPatch(typeof(HTTPManager), "SendRequest", new[] { typeof(HTTPRequest) })]
internal static class DiscoveryPatch
{
    internal static void Prefix(HTTPRequest __0)
    {
        var address = __0?.Uri;
        if (address == null) return;
        if (!address.IsAbsoluteUri)
        {
            SendRequestPatch.ResolveRelative(__0);
            return;
        }
        if (!string.Equals(address.Host, "ns.rec.net", StringComparison.OrdinalIgnoreCase))
            return;
        if (Uri.TryCreate(address.AbsoluteUri, UriKind.Absolute, out var uri))
            Route(__0, uri, Plugin.Settings);
    }

    internal static Uri Route(HTTPRequest request, Uri uri, ClientSettings settings)
    {
        var target = settings.RewriteDiscovery(uri);
        if (target == null) return uri;
        request.Uri = new Il2CppSystem.Uri(target);
        request.MaxRedirects = 0;
        return new Uri(target);
    }
}

[HarmonyPatch(typeof(HTTPManager), "SendRequestImpl", new[] { typeof(HTTPRequest) })]
internal static class SendRequestPatch
{
    private static readonly object Gate = new();
    private static long epoch;
    private static int pendingSessionChanges;
    private static StartupTrace directory;
    private static bool directoryAccepted;
    private static bool requireLocalTls;

    private static long lifetime;

    internal static void Reset()
    {
        lock (Gate)
        {
            Interlocked.Increment(ref lifetime);
            epoch++;
            directory = null;
            requireLocalTls = false;
            directoryAccepted = false;
            pendingSessionChanges = 0;
            Plugin.Tickets.Invalidate();
        }
    }

    internal static void ResolveRelative(HTTPRequest request)
    {
        if (!Plugin.Settings.LocalHttp) return;
        var method = request.MethodType;
        if (method != HTTPMethods.Get && method != HTTPMethods.Post) return;
        StartupTrace snapshot;
        lock (Gate) snapshot = directoryAccepted ? directory : null;
        var uri = snapshot?.StartupEndpoint(request.Uri.OriginalString, method == HTTPMethods.Post);
        if (uri == null) return;
        try { request.Uri = new Il2CppSystem.Uri(uri.AbsoluteUri); }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"Cannot compose relative API request ({error.GetType().Name}).");
            return;
        }
        request.MaxRedirects = 0;
        if (Plugin.Debug.Value) Plugin.Log.LogInfo($"Resolved relative API request {uri.AbsolutePath}.");
    }

    private static void Prefix(HTTPRequest __0)
    {
        long owner = Volatile.Read(ref lifetime);
        var address = __0?.Uri;
        if (address == null) return;
        if (!address.IsAbsoluteUri)
        {
            ResolveRelative(__0);
            return;
        }
        if (!Uri.TryCreate(address.AbsoluteUri, UriKind.Absolute, out var uri)) return;
        var settings = Plugin.Settings;
        // Also handle requests submitted directly to SendRequestImpl.
        uri = DiscoveryPatch.Route(__0, uri, settings);
        var method = __0.MethodType;
        if (Plugin.Debug.Value && method is HTTPMethods.Get or HTTPMethods.Post &&
            uri.AbsolutePath is "/api/gameconfigs/v1/all" or "/api/config/v1/amplitude" or "/api/gamesight/event")
        {
            StartupTrace current;
            lock (Gate) current = directoryAccepted ? directory : null;
            bool matched = current != null && ClientSettings.SameOrigin(uri, current.Api);
            Plugin.Log.LogInfo($"BestHTTP startup {method} {uri.AbsolutePath} matches accepted API origin: {matched}.");
        }
        bool discovery = method == HTTPMethods.Get && uri.AbsolutePath == "/" &&
            ClientSettings.SameOrigin(uri, settings.Discovery);
        bool connection = method == HTTPMethods.Get && uri.AbsolutePath == PhotonTicketCache.ConnectionInfo;
        if (!discovery && !connection && method != HTTPMethods.Post) return;

        long attempt;
        bool capture = true;
        lock (Gate)
        {
            if (owner != lifetime) return;
            bool match = directory != null && ClientSettings.SameOrigin(uri, directory.Match);
            if (discovery)
            {
                // Retain the last trusted origins to observe concurrent account changes.
                directoryAccepted = false;
                Plugin.Tickets.Invalidate();
                attempt = ++epoch;
            }
            else if (connection && (match || settings.IsMatchOrigin(uri)))
            {
                capture = directoryAccepted && match && pendingSessionChanges == 0;
                attempt = capture ? Plugin.Tickets.Invalidate() : 0;
            }
            else if (method == HTTPMethods.Post &&
                     (directory?.IsAccountChange(uri) == true ||
                      match && uri.AbsolutePath is "/player/login" or "/player/logout" or "/player/exclusivelogin"))
            {
                Plugin.Tickets.Invalidate();
                pendingSessionChanges++;
                attempt = lifetime;
            }
            else return;
        }

        // IL2CPP property access and game delegates must run outside the session lock.
        if (method == HTTPMethods.Post)
        {
            try
            {
                __0.MaxRedirects = 0;
                ObserveSessionChange(__0, attempt);
            }
            catch (Exception error)
            {
                // No completion can be relied on. Require fresh discovery before admitting tickets.
                lock (Gate)
                {
                    if (lifetime == attempt)
                    {
                        pendingSessionChanges--;
                        directoryAccepted = false;
                        epoch++;
                    }
                }
                Plugin.Log.LogWarning($"Session observer unavailable ({error.GetType().Name}). Repeat discovery.");
            }
            return;
        }
        __0.MaxRedirects = 0;
        __0.DisableCache = true;
        if (!capture) return;
        if (discovery && Plugin.Debug.Value)
            Plugin.Log.LogInfo($"Discovery GET via {settings.Discovery.Scheme.ToUpperInvariant()} to {settings.Discovery.IdnHost}:{settings.Discovery.Port}.");
        try { ObserveResponse(__0, discovery, attempt, settings); }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"Response observer unavailable ({error.GetType().Name}).");
            if (discovery && settings.LocalHttp)
                throw new InvalidOperationException("Cannot validate the local service directory.");
        }
    }

    private static void ObserveResponse(HTTPRequest request, bool discovery, long attempt, ClientSettings settings)
    {
        int completed = 0;
        var original = request.Callback;
        request.Callback = DelegateSupport.ConvertDelegate<OnRequestFinishedDelegate>(
            (Action<HTTPRequest, HTTPResponse>)((req, resp) =>
            {
                if (Interlocked.Exchange(ref completed, 1) != 0) return;
                bool forwardBody = !discovery;
                try
                {
                    // Skip decoding late bodies, while still forwarding the game's callback.
                    // Commit checks below remain necessary if state changes during decoding.
                    if (discovery)
                    {
                        lock (Gate)
                            if (epoch != attempt) return;
                    }
                    else if (!Plugin.Tickets.IsPending(attempt)) return;
                    if (resp?.StatusCode != 200)
                    {
                        if (discovery && (resp?.StatusCode ?? 0) <= 0)
                            Plugin.Log.LogWarning(settings.LocalHttp
                                ? "Local HTTP discovery failed. Check hosts mappings, TCP 8080 and the allowed test client."
                                : "Discovery failed before HTTP. Check the configured origin with Test-DiscoverySchannel.ps1 and compare the BestHTTP certificate log.");
                        else TraceFailure(resp);
                        return;
                    }
                    if (resp.Data is not { Length: > 0 } data ||
                        data.Length > (discovery ? StartupTrace.MaxBytes : PhotonTicketCache.MaxBytes))
                    {
                        if (Plugin.Debug.Value) Plugin.Log.LogInfo("RecNet response empty or too large.");
                        return;
                    }
                    if (discovery)
                    {
                        var parsed = StartupTrace.Read(resp.DataAsText, settings, out var outcome);
                        lock (Gate)
                        {
                            if (epoch != attempt) return;
                            // Never let an HTTP rediscovery lower the service transport mid-session.
                            if (settings.LocalHttp && parsed != null)
                            {
                                if (parsed.Api.Scheme == "https") requireLocalTls = true;
                                else if (requireLocalTls)
                                {
                                    outcome = "refused local service downgrade";
                                    parsed = null;
                                }
                            }
                            directoryAccepted = parsed != null;
                            if (directoryAccepted)
                            {
                                directory = parsed;
                                forwardBody = true;
                            }
                        }
                        if (parsed == null) Plugin.Log.LogWarning($"RecNet discovery: {outcome}.");
                        else if (Plugin.Debug.Value)
                        {
                            Plugin.Log.LogInfo($"RecNet discovery: {outcome}. API {parsed.Api.Scheme} port {parsed.Api.Port}.");
                            CheckNativeUris(parsed);
                        }
                    }
                    else if (!Plugin.Tickets.Complete(attempt, resp.DataAsText, settings,
                                 DateTimeOffset.UtcNow.ToUnixTimeSeconds()) && Plugin.Debug.Value)
                        Plugin.Log.LogInfo("Connection-info rejected or superseded.");
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"RecNet response inspection failed ({e.GetType().Name}).");
                }
                finally { original?.Invoke(req, forwardBody ? resp : null); }
            }));
    }

    // Check the actual IL2CPP URI constructor before forwarding discovery.
    // This diagnostic never sends requests or changes the accepted response.
    private static void CheckNativeUris(StartupTrace map)
    {
        foreach (var path in new[] { "api/gamesight/event", "api/gameconfigs/v1/all", "api/config/v1/amplitude" })
        {
            try
            {
                var expected = map.StartupEndpoint(path, path == "api/gamesight/event");
                var native = new Il2CppSystem.Uri(expected.AbsoluteUri);
                if (native.IsAbsoluteUri && Uri.TryCreate(native.AbsoluteUri, UriKind.Absolute, out var actual)
                    && actual == expected) continue;
                Plugin.Log.LogWarning($"IL2CPP URI mismatch for {path}.");
                return;
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning($"IL2CPP URI rejected for {path} ({error.GetType().Name}).");
                return;
            }
        }
        Plugin.Log.LogInfo("IL2CPP constructed all three API URIs before RecNet callback.");
    }

    private static void TraceFailure(HTTPResponse response)
    {
        if (!Plugin.Debug.Value) return;
        int status = response?.StatusCode ?? 0;
        if (status <= 0) Plugin.Log.LogInfo("RecNet transport failed. Check DNS, TCP and TLS with preflight.");
        else if (status is 401 or 403) Plugin.Log.LogInfo($"RecNet authentication or authorization rejected (HTTP {status}).");
        else if (status >= 300) Plugin.Log.LogInfo($"RecNet HTTP {status}.");
    }

    // Release before forwarding because login may synchronously request a ticket.
    private static void ObserveSessionChange(HTTPRequest request, long owner)
    {
        var original = request.Callback;
        bool completed = false;
        request.Callback = DelegateSupport.ConvertDelegate<OnRequestFinishedDelegate>(
            (Action<HTTPRequest, HTTPResponse>)((req, resp) =>
            {
                lock (Gate)
                {
                    if (completed) return;
                    completed = true;
                    if (owner == lifetime) pendingSessionChanges--;
                }
                try { TraceFailure(resp); }
                catch (Exception e) { Plugin.Log.LogWarning($"HTTP status unavailable ({e.GetType().Name})."); }
                finally { original?.Invoke(req, resp); }
            }));
    }
}
