using System;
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

    private static void Prefix(HTTPRequest __0)
    {
        if (__0?.Uri == null || !Uri.TryCreate(__0.Uri.AbsoluteUri, UriKind.Absolute, out var uri))
            return;
        var settings = Plugin.Settings;
        var target = settings.RewriteDiscovery(uri);
        if (target != null)
        {
            __0.Uri = new Il2CppSystem.Uri(target);
            uri = new Uri(target);
            __0.MaxRedirects = 0;
        }
        bool discovery = __0.MethodType == HTTPMethods.Get && uri.AbsolutePath == "/" &&
            ClientSettings.SameOrigin(uri, settings.Discovery);
        long attempt;
        lock (Gate)
        {
            bool match = directory != null && ClientSettings.SameOrigin(uri, directory.Match);
            if (discovery)
            {
                directory = null;
                Plugin.Tickets.Invalidate();
                attempt = ++epoch;
            }
            else if (__0.MethodType == HTTPMethods.Post &&
                     (directory?.IsAccountChange(uri) == true ||
                      match && uri.AbsolutePath is "/player/login" or "/player/logout" or "/player/exclusivelogin"))
            {
                __0.MaxRedirects = 0;
                Plugin.Tickets.Invalidate();
                ObserveSessionChange(__0);
                return;
            }
            else if (__0.MethodType == HTTPMethods.Get && uri.AbsolutePath == PhotonTicketCache.ConnectionInfo &&
                     (match || settings.IsMatchOrigin(uri)))
            {
                __0.MaxRedirects = 0;
                __0.DisableCache = true;
                if (!match || pendingSessionChanges != 0) return;
                attempt = Plugin.Tickets.Invalidate();
            }
            else return;
        }
        __0.MaxRedirects = 0;
        __0.DisableCache = true;
        var original = __0.Callback;
        __0.Callback = DelegateSupport.ConvertDelegate<OnRequestFinishedDelegate>(
            (Action<HTTPRequest, HTTPResponse>)((req, resp) =>
            {
                try
                {
                    if (resp?.StatusCode == 200 && resp.Data is { Length: > 0 } data &&
                        data.Length <= (discovery ? StartupTrace.MaxBytes : PhotonTicketCache.MaxBytes))
                    {
                        if (discovery)
                        {
                            var parsed = StartupTrace.Read(resp.DataAsText, settings, out var outcome);
                            lock (Gate)
                                {
                                    if (epoch != attempt) return;
                                    directory = parsed;
                                }
                            if (Plugin.Debug.Value) Plugin.Log.LogInfo($"RecNet discovery: {outcome}.");
                        }
                        else
                            Plugin.Tickets.Complete(attempt, resp.DataAsText, settings,
                                DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"RecNet response inspection failed ({e.GetType().Name}).");
                }
                finally { original?.Invoke(req, resp); }
            }));
    }

    // Release before forwarding: login callbacks may synchronously request a ticket.
    private static void ObserveSessionChange(HTTPRequest request)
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
                    pendingSessionChanges--;
                }
                original?.Invoke(req, resp);
            }));
        pendingSessionChanges++;
    }
}
