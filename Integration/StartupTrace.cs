using System;
using System.Text.Json;
using System.Collections.Generic;

namespace RecNetPlugin;

internal sealed record StartupTrace(Uri Auth, Uri Match, Uri Api)
{
    internal const int MaxBytes = 131072;
    private static readonly string[] RequiredServices =
        "Accounts AI API Auth Cards CDN Chat Clubs CMS Commerce Data Discovery Econ Geo Images Leaderboard Link Lists Matchmaking Moderation Notifications PlatformNotifications PlayerSettings RoomComments RoomieIntegrations Rooms Storage Strings StringsCDN Studio Thorn Videos WWW".Split(' ');

    internal static bool LocalHostsReady()
    {
        // Require explicit local mappings instead of relying on public DNS.
        var hosts = System.IO.Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");
        return CheckHosts(System.IO.File.ReadLines(hosts));
    }

    internal static bool CheckHosts(IEnumerable<string> lines)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string selected = null;
        foreach (var raw in lines)
        {
            var fields = raw.Split('#')[0].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < fields.Length; i++)
            {
                if (!fields[i].TrimEnd('.').EndsWith(".rec.test", StringComparison.OrdinalIgnoreCase)) continue;
                if (fields[0] != "127.0.0.1" && fields[0] != "192.168.1.219") return false;
                selected ??= fields[0];
                if (selected != fields[0]) return false;
                names.Add(fields[i].TrimEnd('.'));
            }
        }
        foreach (var key in RequiredServices)
            if (!names.Contains(new Uri(ClientSettings.LocalService(key)).Host)) return false;
        return names.Contains("ns.rec.test");
    }

    internal static StartupTrace Read(string body, ClientSettings settings, out string outcome)
    {
        outcome = "invalid service map";
        if (string.IsNullOrEmpty(body) || body.Length > MaxBytes)
            return null;
        return ReadBytes(System.Text.Encoding.UTF8.GetBytes(body), settings, out outcome);
    }

    internal static StartupTrace ReadBytes(ReadOnlyMemory<byte> body, ClientSettings settings, out string outcome)
    {
        outcome = "invalid service map";
        if (body.IsEmpty || body.Length > MaxBytes) return null;
        if (body.Span.StartsWith(System.Text.Encoding.UTF8.Preamble)) body = body[3..];
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;
            // An empty match override follows the whole directory, never individual entries.
            bool? tls = settings.Match == null ? null : settings.LocalTlsServices;
            var origins = new HashSet<Uri> { settings.Discovery };
            var services = new Dictionary<string, Uri>(StringComparer.Ordinal);
            foreach (var entry in root.EnumerateObject())
            {
                if (entry.Value.ValueKind != JsonValueKind.String) return null;
                var value = entry.Value.GetString();
                Uri origin;
                if (settings.LocalHttp)
                {
                    tls ??= value.StartsWith("https://", StringComparison.Ordinal);
                    if (Array.IndexOf(RequiredServices, entry.Name) < 0 ||
                        value != ClientSettings.LocalService(entry.Name, tls.Value))
                    {
                        outcome = tls.Value ? "expected complete local HTTPS directory" :
                            "expected complete isolated HTTP directory";
                        return null;
                    }
                    origin = new Uri(value);
                }
                else if (!ClientSettings.TryParseOrigin(value, out origin)) return null;
                if (!origins.Add(origin) || !services.TryAdd(entry.Name, origin))
                    return null;
            }
            foreach (var required in RequiredServices)
                if (!services.ContainsKey(required))
                {
                    outcome = $"missing service {required}";
                    return null;
                }
            if (settings.Match != null && !settings.IsMatchOrigin(services["Matchmaking"]))
            {
                outcome = "MatchUrl differs from discovery";
                return null;
            }

            outcome = "service origins accepted";
            return new(services["Auth"], services["Matchmaking"], services["API"]);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Only the three startup requests with a known service and verb.
    // Never let an endpoint supply an authority, scheme or fragment.
    internal Uri StartupEndpoint(string relative, bool post)
    {
        if (string.IsNullOrEmpty(relative) || relative.Length > 4096 ||
            relative.Contains('#') || relative.Contains('\\') ||
            System.Linq.Enumerable.Any(relative, c => char.IsControl(c) || char.IsWhiteSpace(c))) return null;
        if (relative[0] == '/') relative = relative[1..];
        int query = relative.IndexOf('?');
        var path = query < 0 ? relative : relative[..query];
        if (post ? path != "api/gamesight/event" :
            path is not ("api/gameconfigs/v1/all" or "api/config/v1/amplitude")) return null;
        return new Uri(Api, relative);
    }

    internal bool IsAccountChange(Uri uri) =>
        ClientSettings.SameOrigin(uri, Auth) && uri.AbsolutePath is "/connect/token" or "/account/me/changepassword";

}
