using System;
using System.Text.Json;
using System.Collections.Generic;

namespace RecNetPlugin;

internal sealed record ServiceDirectory(Uri Auth, Uri Match, Uri Api)
{
    internal const int MaxBytes = 131072;
    private static readonly string[] RequiredServices =
        "Accounts AI API Auth Cards CDN Chat Clubs CMS Commerce Data Discovery Econ Geo Images Leaderboard Link Lists Matchmaking Moderation Notifications PlatformNotifications PlayerSettings RoomComments RoomieIntegrations Rooms Storage Strings StringsCDN Studio Thorn Videos WWW".Split(' ');

    // Indices also form the seen-key bitset for the fixed 0.10.8 contract.
    private static readonly Dictionary<string, int> Indices = BuildIndices();
    private static readonly string[] Plain = Array.ConvertAll(RequiredServices, key => ClientSettings.LocalService(key));
    private static readonly string[] Secure = Array.ConvertAll(RequiredServices, key => ClientSettings.LocalService(key, true));
    private static readonly ServiceDirectory Local = LocalMap(Plain);
    private static readonly ServiceDirectory LocalTls = LocalMap(Secure);

    private static Dictionary<string, int> BuildIndices()
    {
        var result = new Dictionary<string, int>(RequiredServices.Length, StringComparer.Ordinal);
        for (int i = 0; i < RequiredServices.Length; ++i) result.Add(RequiredServices[i], i);
        return result;
    }

    private static ServiceDirectory LocalMap(string[] origins) =>
        new(new Uri(origins[Indices["Auth"]]), new Uri(origins[Indices["Matchmaking"]]), new Uri(origins[Indices["API"]]));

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

    internal static ServiceDirectory Read(string body, ClientSettings settings, out string outcome)
    {
        outcome = "invalid service map";
        if (string.IsNullOrEmpty(body) || body.Length > MaxBytes)
            return null;
        return ReadBytes(System.Text.Encoding.UTF8.GetBytes(body), settings, out outcome);
    }

    internal static ServiceDirectory ReadBytes(ReadOnlyMemory<byte> body, ClientSettings settings, out string outcome)
    {
        outcome = "invalid service map";
        if (body.IsEmpty || body.Length > MaxBytes) return null;
        if (body.Span.StartsWith(System.Text.Encoding.UTF8.Preamble)) body = body[3..];
        var reader = new Utf8JsonReader(body.Span);
        try
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return null;
            ulong seen = 0;
            string[] profile = settings.Match == null ? null : settings.LocalTlsServices ? Secure : Plain;
            // Public deployments may have custom host labels and extra services.
            var origins = settings.LocalHttp ? null : new HashSet<Uri> { settings.Discovery };
            HashSet<string> extra = null;
            Uri auth = null, match = null, api = null;
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var key = reader.GetString();
                bool known = Indices.TryGetValue(key, out int index);
                if (known)
                {
                    ulong flag = 1UL << index;
                    if ((seen & flag) != 0) return null;
                    seen |= flag;
                }
                else if (settings.LocalHttp || !(extra ??= new(StringComparer.Ordinal)).Add(key)) return null;

                if (!reader.Read() || reader.TokenType != JsonTokenType.String) return null;
                if (settings.LocalHttp)
                {
                    profile ??= reader.ValueTextEquals(Secure[index]) ? Secure : Plain;
                    if (!reader.ValueTextEquals(profile[index])) return null;
                }
                else
                {
                    if (!ClientSettings.TryParseOrigin(reader.GetString(), out var origin) || !origins.Add(origin))
                        return null;
                    if (key == "API") api = origin;
                    else if (key == "Auth") auth = origin;
                    else if (key == "Matchmaking") match = origin;
                }
            }
            if (reader.TokenType != JsonTokenType.EndObject || reader.Read()) return null;
            for (int i = 0; i < RequiredServices.Length; ++i)
                if ((seen & (1UL << i)) == 0)
                {
                    outcome = $"missing service {RequiredServices[i]}";
                    return null;
                }
            var directory = settings.LocalHttp ? (profile == Secure ? LocalTls : Local)
                                               : new ServiceDirectory(auth, match, api);
            if (settings.Match != null && !settings.IsMatchOrigin(directory.Match))
            {
                outcome = "MatchUrl differs from discovery";
                return null;
            }
            outcome = "service origins accepted";
            return directory;
        }
        catch (JsonException) { return null; }
        catch (InvalidOperationException) { return null; } // Invalid UTF-8 string.
    }

    internal bool IsAccountChange(Uri uri) =>
        ClientSettings.SameOrigin(uri, Auth) && uri.AbsolutePath is "/connect/token" or "/account/me/changepassword";

}
