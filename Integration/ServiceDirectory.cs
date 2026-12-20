using System;
using System.Collections.Generic;
using System.Text.Json;

namespace RecNetPlugin;

internal sealed record ServiceDirectory(Uri Auth, Uri Match, Uri Api, Uri Collector = null)
{
    internal int ServiceCount { get; private init; }
    internal const int MaxBytes = 131072;
    private static readonly string[] Required =
        "Accounts AI API Auth Cards CDN Chat Clubs CMS Commerce Data Discovery Econ Geo Images Leaderboard Link Lists Matchmaking Moderation Notifications PlatformNotifications PlayerSettings RoomComments RoomieIntegrations Rooms Storage Strings StringsCDN Studio Thorn Videos WWW".Split(' ');
    private static readonly string[] Optional = { "BugReporting", "GameLogs", "DataCollection" };
    internal static readonly string[] Startup = { "/api/gamesight/event", "/api/gameconfigs/v1/all", "/api/config/v1/amplitude" };

    // KromaRec 0.10.9 uses one DNS suffix and public port. Allow subdomain overrides,
    // including moderation on API, without trusting arbitrary sibling domains.
    internal static ServiceDirectory ReadBytes(byte[] body, ClientSettings settings)
    {
        if (body == null || body.Length is 0 or > MaxBytes) return null;
        var ns = settings.Discovery;
        try
        {
            using var json = JsonDocument.Parse(body);
            var map = new Dictionary<string,Uri>(StringComparer.Ordinal);
            var hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ns.IdnHost };
            foreach (var item in json.RootElement.EnumerateObject())
            {
                if (Array.IndexOf(Required,item.Name) < 0 && Array.IndexOf(Optional,item.Name) < 0) return null;
                var raw = item.Value.GetString();
                if (raw == null || raw.EndsWith("/") || raw.EndsWith(":")) return null;
                var origin = Origin.Parse(raw, settings.LocalHttp);
                if (origin.Scheme != ns.Scheme || origin.Port != ns.Port ||
                    origin.HostNameType != UriHostNameType.Dns || !map.TryAdd(item.Name, origin)) return null;
                if (item.Name != "Moderation" && !hosts.Add(origin.IdnHost)) return null;
            }
            foreach (string key in Required) if (!map.ContainsKey(key)) return null;
            if (map.Count != Required.Length && map.Count != Required.Length + Optional.Length) return null;
            if (map["Moderation"] != map["API"] && !hosts.Add(map["Moderation"].IdnHost)) return null;
            var api = map["API"].IdnHost;
            int dot = api.IndexOf('.');
            if (dot <= 0) return null;
            var domain = api.Substring(dot + 1);
            if (!domain.Contains('.') || (ns.IdnHost != domain && !Under(ns.IdnHost, domain))) return null;
            foreach (var entry in map.Values) if (!Under(entry.IdnHost, domain)) return null;
            map.TryGetValue("DataCollection", out var collector);
            return new(map["Auth"], map["Matchmaking"], map["API"], collector) { ServiceCount = map.Count };
        }
        catch (Exception e) when (e is ArgumentException or JsonException or InvalidOperationException or FormatException)
        { return null; }
    }

    private static bool Under(string host, string domain) =>
        host.IndexOf('.') > 0 && host.Substring(host.IndexOf('.') + 1) == domain;

    internal bool IsAccountChange(Uri uri) =>
        (ClientSettings.SameOrigin(uri, Auth) && uri.AbsolutePath is "/connect/token" or "/account/me/changepassword") ||
        (ClientSettings.SameOrigin(uri, Match) && uri.AbsolutePath is "/player/login" or "/player/logout" or "/player/exclusivelogin");
}
