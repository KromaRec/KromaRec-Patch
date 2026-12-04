// Managed signatures for resolver tests. These types do not emulate IL2CPP or Photon.
public sealed class LCBFGLBDFHG
{
    internal static System.Action<string> Observer { get; set; }
    public LCBFGLBDFHG(string subject) { User = subject; Observer?.Invoke(subject); }
    public string User { get; }
    public string Parameters { get; private set; }
    public AuthMode Mode { get; set; } = AuthMode.None;
    public void Add(string key, string value) => Parameters = key + "=" + System.Uri.EscapeDataString(value);
}
internal enum PPHMFCHPECA { Unused }

internal sealed class GICDPFOMCGN : ExitGames.Client.Photon.PhotonPeer
{
    public bool IGAAMJJJFKB(string app, string version, LCBFGLBDFHG auth, string region, bool lobby) => false;

    public bool CADOCIIEJAD(string app, string version, LCBFGLBDFHG auth, string region,
                            PPHMFCHPECA encryption, ExitGames.Client.Photon.ConnectionProtocol protocol) => false;
}

namespace ExitGames.Client.Photon
{
    internal class PhotonPeer { public string ServerAddress { get; set; } public bool IsEncryptionAvailable { get; set; } }
    public enum ConnectionProtocol { Udp }
}

public enum AuthMode : byte { Custom = 0, None = 255 }
internal class AuthFixture
{
    public AuthFixture(string subject) { Subject = subject; }
    public string Subject { get; }
    public string Query { get; private set; }
    public AuthMode Mode { get; set; } = AuthMode.None;
    public void Append(string key, string value) => Query = System.Uri.EscapeDataString(key) + "=" + System.Uri.EscapeDataString(value);
}
internal class AmbiguousAuth
{
    public AmbiguousAuth(string subject) { }
    public void First(string key, string value) { }
    public void Second(string key, string value) { }
}
