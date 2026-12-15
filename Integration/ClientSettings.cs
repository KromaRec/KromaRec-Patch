using System;
namespace RecNetPlugin;

internal sealed record ClientSettings(Uri Discovery, string NameServer, int NamePort, string Region, string AppId)
{
    internal bool LocalHttp => Discovery.Scheme == "http";
    internal bool IsNameServer(string endpoint) =>
        string.Equals(endpoint, $"{NameServer}:{NamePort}", StringComparison.OrdinalIgnoreCase);

    internal static bool SameOrigin(Uri request, Uri origin) =>
        request.IsAbsoluteUri && request.Scheme == origin.Scheme && request.UserInfo.Length == 0 &&
        request.Port == origin.Port && string.Equals(request.IdnHost, origin.IdnHost, StringComparison.OrdinalIgnoreCase);

    internal string RewriteDiscovery(Uri uri) =>
        uri.Scheme is "http" or "https" && uri.IdnHost == "ns.rec.net" && uri.UserInfo.Length == 0
            ? Discovery.GetLeftPart(UriPartial.Authority) + uri.PathAndQuery : null;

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
}
