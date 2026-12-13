using System;
using System.Net;
using System.Net.Sockets;

namespace RecNetPlugin;

internal sealed record ClientSettings(Uri Discovery, Uri Match, string NameServer, int NamePort,
                                      string Region, string AppId)
{
    private readonly string nameServerAddress = $"{NameServer}:{NamePort}";

    internal static void CheckUnique(System.Collections.Generic.IEnumerable<string> lines)
    {
        var seen = new System.Collections.Generic.HashSet<(string, string)>();
        string section = "";
        int number = 0;
        foreach (var raw in lines)
        {
            number++;
            var line = raw.Trim();
            if (line.Length == 0 || line[0] is '#' or ';') continue;
            if (line[0] == '[' && line[^1] == ']')
            {
                section = line[1..^1].Trim().ToUpperInvariant();
                continue;
            }
            int split = line.IndexOf('=');
            if (split > 0 && !seen.Add((section, line[..split].Trim().ToUpperInvariant())))
                throw new ArgumentException($"Duplicate patch setting at line {number}. Keep only one definition.");
        }
    }

    internal static ClientSettings Parse(string backend, string match, string host, int port,
                                         string region, string appId)
    {
        var discovery = ParseOrigin(backend, "Backend.BaseUrl");
        var matchOrigin = string.IsNullOrEmpty(match) ? null : ParseOrigin(match, "Backend.MatchUrl");
        if (matchOrigin != null && discovery.Scheme != matchOrigin.Scheme &&
            !(discovery.Scheme == "http" && matchOrigin == new Uri("https://match.rec.test")))
            throw new ArgumentException("Discovery and MatchUrl must use the same transport.");
        if (Uri.CheckHostName(host) != UriHostNameType.Dns &&
            !(IPAddress.TryParse(host, out var ip) && ip.AddressFamily == AddressFamily.InterNetwork &&
              host == ip.ToString()))
            throw new ArgumentException("Photon.NameServerHost must be a DNS name or IPv4 address.");
        if (port is < 1 or > 65535)
            throw new ArgumentException("Photon.NameServerPort must be between 1 and 65535.");
        if (region == null || region.Length is < 2 or > 16 || !Array.TrueForAll(region.ToCharArray(),
                c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))
            throw new ArgumentException("Photon.Region must contain 2–16 lowercase ASCII letters, digits or hyphens.");
        if (!Guid.TryParseExact(appId, "D", out var id) || id == Guid.Empty || id.ToString("D") != appId)
            throw new ArgumentException("Photon.RealtimeAppId must be a nonzero lowercase UUID.");
        return new(discovery, matchOrigin, host, port, region, appId);
    }

    internal bool LocalHttp => Discovery.Scheme == Uri.UriSchemeHttp;

    // A configured HTTPS match pin selects TLS for the entire local directory.
    internal bool LocalTlsServices => LocalHttp && Match?.Scheme == "https";

    internal static string LocalService(string key, bool tls = false)
    {
        var label = key switch
        {
            "Matchmaking" => "match",
            "Images" => "img",
            "Notifications" => "notify",
            "StringsCDN" => "strings-cdn",
            _ => key.ToLowerInvariant()
        };
        return tls ? $"https://{label}.rec.test" : $"http://{label}.rec.test:8080";
    }

    private static Uri ParseOrigin(string value, string key)
    {
        var local = LocalService(key == "Backend.BaseUrl" ? "ns" : "Matchmaking");
        if (value == local || value == local + "/") return new Uri(local);
        if (!TryParseOrigin(value, out var uri))
            throw new ArgumentException($"{key} must be an HTTPS origin without credentials, path, query or fragment.");
        return uri;
    }

    internal static bool TryParseOrigin(string value, out Uri uri) =>
        Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.Port is >= 1 and <= 65535 && uri.UserInfo.Length == 0 && uri.PathAndQuery == "/" &&
        uri.Fragment.Length == 0 && !value.Contains('@') && !value.Contains('\\') &&
        value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
        value.AsSpan(8).TrimEnd('/').IndexOfAny('/', '?', '#') < 0 &&
        !value.EndsWith("//", StringComparison.Ordinal) &&
        !System.Linq.Enumerable.Any(value, c => char.IsWhiteSpace(c) || char.IsControl(c));

    internal string RewriteDiscovery(Uri uri)
    {
        if (uri == null || !uri.IsAbsoluteUri ||
            !string.Equals(uri.Host, "ns.rec.net", StringComparison.OrdinalIgnoreCase) ||
            uri.UserInfo.Length != 0 || uri.Scheme is not ("https" or "http"))
            return null;

        return Discovery.GetLeftPart(UriPartial.Authority) + uri.PathAndQuery;
    }

    internal static bool SameOrigin(Uri request, Uri origin) =>
        request.Scheme == origin.Scheme && request.UserInfo.Length == 0 &&
        request.Port == origin.Port && string.Equals(request.IdnHost, origin.IdnHost, StringComparison.OrdinalIgnoreCase);

    internal bool IsMatchOrigin(Uri uri, Uri discovered = null) =>
        (Match ?? discovered) is Uri expected && SameOrigin(uri, expected);

    internal bool IsNameServer(string endpoint) =>
        string.Equals(endpoint, nameServerAddress, StringComparison.OrdinalIgnoreCase);
}
