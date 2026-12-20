using System;
using System.Threading;
using BestHTTP;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace RecNetPlugin.Patches;

// Keep RecFlare's one routing hook. Do not construct replacement BestHTTP requests.
[HarmonyPatch(typeof(HTTPManager), "SendRequest", new Type[] { typeof(HTTPRequest) })]
internal static class SendRequestPatch
{
    private static readonly object Gate = new();
    private static ServiceDirectory directory;
    internal static ServiceDirectory Current => Volatile.Read(ref directory);
    private static long epoch;
    private static int changing;
    private enum Kind { Discovery, Ticket, Account }

    private static long BeginDiscovery()
    {
        lock (Gate)
        {
            directory = null;
            Plugin.Tickets.Invalidate();
            return ++epoch;
        }
    }

    private static void Prefix(HTTPRequest __0)
    {
        var address = __0?.Uri;
        if (address == null || !address.IsAbsoluteUri ||
            (__0.MethodType != HTTPMethods.Get && __0.MethodType != HTTPMethods.Post) ||
            !Uri.TryCreate(address.AbsoluteUri, UriKind.Absolute, out var uri)) return;
        var settings = Plugin.Settings;
        bool get = __0.MethodType == HTTPMethods.Get;
        long started = 0;
        if (get && settings.RewriteDiscovery(uri) is string target)
        {
            // Close admission before native construction, including a failed conversion.
            if (uri.AbsolutePath == "/") started = BeginDiscovery();
            // Build once from the configured authority. Do not inherit a previous port.
            var result = new Il2CppSystem.Uri(target);
            if (!ClientSettings.SameOrigin(new Uri(result.AbsoluteUri), settings.Discovery))
                throw new InvalidOperationException("Discovery origin mismatch.");
            __0.Uri = result;
            uri = new Uri(result.AbsoluteUri);
        }

        Kind kind;
        long generation, owner;
        lock (Gate)
        {
            if (get && uri.AbsolutePath == "/" && ClientSettings.SameOrigin(uri, settings.Discovery))
            {
                generation = started == 0 ? BeginDiscovery() : started;
                kind = Kind.Discovery;
            }
            else if (directory == null) return;
            else if (get && uri.AbsolutePath == PhotonTicketCache.ConnectionInfo &&
                     ClientSettings.SameOrigin(uri, directory.Match))
            {
                generation = Plugin.Tickets.Invalidate();
                if (changing != 0) return;
                kind = Kind.Ticket;
            }
            else if (!get && directory.IsAccountChange(uri))
            {
                changing++;
                generation = Plugin.Tickets.Invalidate();
                kind = Kind.Account;
            }
            else
            {
                if (Plugin.Debug.Value && ClientSettings.SameOrigin(uri, directory.Api) &&
                    Array.IndexOf(ServiceDirectory.Startup, uri.AbsolutePath) >= 0)
                    Plugin.Log.LogInfo($"BestHTTP dispatch {uri.Scheme} port {uri.Port} {uri.AbsolutePath}");
                return;
            }
            owner = kind == Kind.Discovery ? generation : epoch;
        }

        try
        {
            __0.MaxRedirects = 0;
            if (kind != Kind.Account) __0.DisableCache = true;
            if (kind == Kind.Discovery && Plugin.Debug.Value)
                Plugin.Log.LogInfo($"Discovery GET {uri.Scheme}://{uri.IdnHost}:{uri.Port} dispatchThread={Environment.CurrentManagedThreadId}");
            if (kind == Kind.Discovery && Plugin.Debug.Value && uri.Scheme == "https")
                DiscoveryTls.Snapshot(__0, false);
            var original = __0.Callback;
            int completed = 0;
            __0.Callback = DelegateSupport.ConvertDelegate<OnRequestFinishedDelegate>(
                (Action<HTTPRequest, HTTPResponse>)((req, resp) =>
                {
                    if (Interlocked.Exchange(ref completed, 1) != 0) return;
                    if (kind == Kind.Discovery && Plugin.Debug.Value && uri.Scheme == "https")
                        DiscoveryTls.Snapshot(req, true);
                    bool forward = kind != Kind.Discovery;
                    bool acceptedDirectory = false;
                    try
                    {
                        if (kind == Kind.Account)
                        {
                            lock (Gate) changing--;
                        }
                        else if (resp?.StatusCode != 200)
                        {
                            // Transport failures and HTTP errors belong to the game's own handler.
                            // Preserve even a non-null status-zero response, without accepting it.
                            int status = resp?.StatusCode ?? 0;
                            forward |= status <= 0 || status is >= 400 and <= 599;
                            if (status <= 0)
                                Plugin.Log.LogWarning($"{kind} failed before HTTP ({uri.Scheme} port {uri.Port}). Check the first native transport exception.");
                            else
                                Plugin.Log.LogWarning($"{kind} failed, HTTP status {status}.");
                        }
                        else if (kind == Kind.Discovery)
                        {
                            forward = acceptedDirectory = original != null && SameRequest(req, uri) && Accept(resp, generation, settings);
                        }
                        else if (SameRequest(req, uri) && resp.Data is { Length: > 0 and <= PhotonTicketCache.MaxBytes })
                        {
                            bool accepted = Plugin.Tickets.Complete(generation, resp.DataAsText, settings,
                                DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                            if (Plugin.Debug.Value) Plugin.Log.LogInfo($"Match ticket accepted={accepted}");
                        }
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.LogWarning($"{kind} validation failed ({e.GetType().Name}).");
                    }
                    if (kind == Kind.Discovery && !forward)
                        Plugin.Log.LogWarning("Discovery rejected. Check generation, callback, service directory and original request.");
                    try
                    {
                        original?.Invoke(req, forward ? resp : null);
                    }
                    catch
                    {
                        lock (Gate)
                        {
                            if (kind == Kind.Discovery && generation == epoch)
                            {
                                directory = null;
                                Plugin.Tickets.Invalidate();
                            }
                            if (kind == Kind.Ticket) Plugin.Tickets.Revoke(generation);
                        }
                        if (kind == Kind.Discovery && Plugin.Debug.Value)
                            Plugin.Log.LogWarning("Discovery original callback threw.");
                        throw;
                    }
                    if (kind == Kind.Discovery && Plugin.Debug.Value)
                        Plugin.Log.LogInfo($"Discovery callback returned, present={original != null}, forwarded={forward && original != null && resp != null}, accepted={acceptedDirectory}, callbackThread={Environment.CurrentManagedThreadId}");
                }));
        }
        catch
        {
            lock (Gate)
            {
                if (kind == Kind.Account) changing--;
                // Conversion may fail after a newer discovery has already completed.
                if (owner == epoch)
                {
                    directory = null;
                    epoch++;
                    Plugin.Tickets.Invalidate();
                }
            }
            throw;
        }
    }

    private static bool SameRequest(HTTPRequest request, Uri expected)
    {
        // A 200 alone does not establish a successful exchange at the intended
        // origin. BestHTTP exposes the original and the effective URI separately.
        return request != null && request.Exception == null &&
            Matches(request.Uri, expected) && Matches(request.CurrentUri, expected);
    }

    private static bool Matches(Il2CppSystem.Uri address, Uri expected) =>
        address != null && address.IsAbsoluteUri &&
        Uri.TryCreate(address.AbsoluteUri, UriKind.Absolute, out var actual) &&
        ClientSettings.SameOrigin(actual, expected) && actual.PathAndQuery == expected.PathAndQuery &&
        actual.Fragment.Length == 0;

    private static bool Accept(HTTPResponse response, long generation, ClientSettings settings)
    {
        if (response.Data is not { Length: > 0 and <= ServiceDirectory.MaxBytes } data) return false;
        var map = ServiceDirectory.ReadBytes((byte[])data, settings);
        if (map == null) return false;
        foreach (var route in ServiceDirectory.Startup)
        {
            var absolute = new Uri(map.Api, route);
            var native = new Il2CppSystem.Uri(absolute.AbsoluteUri);
            if (!native.IsAbsoluteUri || new Uri(native.AbsoluteUri) != absolute) return false;
        }
        lock (Gate)
        {
            if (epoch != generation) return false;
            directory = map;
        }
        if (Plugin.Debug.Value)
            Plugin.Log.LogInfo($"Directory accepted, API {map.Api.Scheme} port {map.Api.Port}. Three URI round trips passed. services={map.ServiceCount}");
        return true;
    }
}
