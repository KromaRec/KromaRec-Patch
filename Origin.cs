using System;
using System.Net;

namespace RecNetPlugin;

internal static class Origin
{
    internal static Uri Parse(string value, bool localHttp)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.Port <= 0 ||
            value.Contains('\\') || value.Contains('@'))
            throw new ArgumentException("Expected a bare RecNet origin.");
        var host = uri.IdnHost;
        bool local = host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".test", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip));
        if (uri.Scheme != "https" && !(uri.Scheme == "http" && localHttp && local))
            throw new ArgumentException("Use HTTPS or explicitly enable HTTP on loopback or a .test host.");
        return uri;
    }
}
