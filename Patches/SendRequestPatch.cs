using System;
using System.Threading;
using BestHTTP;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace RecNetPlugin.Patches;

[HarmonyPatch(typeof(HTTPManager), "SendRequestImpl", new[] { typeof(HTTPRequest) })]
internal static class SendRequestPatch
{
    private static readonly object Gate = new();
    private static long epoch;
    private static int pendingSessionChanges;
    private static StartupTrace directory;
    private static bool directoryAccepted;

    private static long lifetime;

    internal static void Reset()
    {
        lock (Gate)
        {
            Interlocked.Increment(ref lifetime);
            epoch++;
            directory = null;
            directoryAccepted = false;
            pendingSessionChanges = 0;
            Plugin.Tickets.Invalidate();
        }
    }

    private static void Prefix(HTTPRequest __0)
    {
        long owner = Volatile.Read(ref lifetime);
        var address = __0?.Uri;
        if (address == null || !Uri.TryCreate(address.AbsoluteUri, UriKind.Absolute, out var uri))
            return;
        var settings = Plugin.Settings;
        var target = settings.RewriteDiscovery(uri);
        if (target != null)
        {
            __0.Uri = new Il2CppSystem.Uri(target);
            uri = new Uri(target);
            __0.MaxRedirects = 0;
        }
        var method = __0.MethodType;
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
        try { ObserveResponse(__0, discovery, attempt, settings); }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"Response observer unavailable ({error.GetType().Name}).");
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
                        TraceFailure(resp);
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
                            directoryAccepted = parsed != null;
                            if (directoryAccepted) directory = parsed;
                        }
                        if (Plugin.Debug.Value) Plugin.Log.LogInfo($"RecNet discovery: {outcome}.");
                    }
                    else if (!Plugin.Tickets.Complete(attempt, resp.DataAsText, settings,
                                 DateTimeOffset.UtcNow.ToUnixTimeSeconds()) && Plugin.Debug.Value)
                        Plugin.Log.LogInfo("Connection-info rejected or superseded.");
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"RecNet response inspection failed ({e.GetType().Name}).");
                }
                finally { original?.Invoke(req, resp); }
            }));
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
