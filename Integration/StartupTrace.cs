using System;
using System.Text.Json;
using System.Collections.Generic;

namespace RecNetPlugin;

internal sealed record StartupTrace(Uri Auth, Uri Match)
{
    internal const int MaxBytes = 131072;
    private static readonly string[] RequiredServices =
        "Accounts AI API Auth Cards CDN Chat Clubs CMS Commerce Data Discovery Econ Geo Images Leaderboard Link Lists Matchmaking Moderation Notifications PlatformNotifications PlayerSettings RoomComments RoomieIntegrations Rooms Storage Strings StringsCDN Studio Thorn Videos WWW".Split(' ');

    internal static StartupTrace Read(string body, ClientSettings settings, out string outcome)
    {
        outcome = "invalid service map";
        if (string.IsNullOrEmpty(body) || body.Length > MaxBytes)
            return null;
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;
            // Backend 0.10.6 assigns a distinct HTTPS authority to every service.
            var origins = new HashSet<Uri> { settings.Discovery };
            var services = new Dictionary<string, Uri>(StringComparer.Ordinal);
            foreach (var entry in root.EnumerateObject())
            {
                if (entry.Value.ValueKind != JsonValueKind.String ||
                    !ClientSettings.TryParseOrigin(entry.Value.GetString(), out var origin) ||
                    !origins.Add(origin) || !services.TryAdd(entry.Name, origin))
                    return null;
            }
            foreach (var required in RequiredServices)
                if (!services.ContainsKey(required)) return null;
            if (settings.Match != null && !settings.IsMatchOrigin(services["Matchmaking"]))
            {
                outcome = "MatchUrl differs from discovery";
                return null;
            }

            outcome = "service origins accepted";
            return new(services["Auth"], services["Matchmaking"]);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal bool IsAccountChange(Uri uri) =>
        ClientSettings.SameOrigin(uri, Auth) && uri.AbsolutePath is "/connect/token" or "/account/me/changepassword";

}
