using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using RecNetPlugin;

internal static class Preflight
{
    internal static async Task Run(string[] args)
    {
        if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--loopback"))
            throw new ArgumentException("Expected a profile path and optional --loopback");
        var lines = File.ReadAllLines(args[0]);
        ClientSettings.CheckUnique(lines);
        string Get(string key) => lines.Select(x=>x.Trim()).Single(x=>x.Split('=',2)[0].Trim()==key).Split('=',2)[1].Trim();
        var ns = Origin.Parse(Get("RecNet NameServer Host"), bool.Parse(Get("Allow Local HTTP")));
        if (ns.IdnHost == "ns.example.org") throw new ArgumentException("Replace the example domain before testing.");
        var settings = new ClientSettings(ns, Get("Photon NameServer"), int.Parse(Get("Photon NameServer Port")),
            Get("Region"), Get("App Id Realtime"));
        using var handler = new SocketsHttpHandler { AllowAutoRedirect=false, UseCookies=false, UseProxy=false };
        handler.SslOptions.CertificateRevocationCheckMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.Online;
        handler.SslOptions.RemoteCertificateValidationCallback = TlsReport.Validate;
        if (args.Length == 2)
        {
            Console.WriteLine("Loopback override active. DNS routing is untested.");
            handler.ConnectCallback = async (ctx,ct) =>
            {
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    await socket.ConnectAsync(IPAddress.Loopback,ctx.DnsEndPoint.Port,ct);
                    return new NetworkStream(socket, true);
                }
                catch { socket.Dispose(); throw; }
            };
        }
        using var client = new HttpClient(handler){Timeout=TimeSpan.FromSeconds(30), MaxResponseContentBufferSize=4194304};
        async Task<byte[]> Fetch(Uri uri, bool post=false)
        {
            Console.WriteLine($"{(post?"POST":"GET")} {uri.Scheme}://{uri.Host}:{uri.Port}{uri.AbsolutePath}");
            using var response = post ? await client.PostAsync(uri, new ByteArrayContent(Array.Empty<byte>())) : await client.GetAsync(uri);
            if (response.StatusCode != HttpStatusCode.OK) throw new IOException($"HTTP {(int)response.StatusCode}");
            return await response.Content.ReadAsByteArrayAsync();
        }
        var body = await Fetch(ns);
        var map = ServiceDirectory.ReadBytes(body,settings) ?? throw new InvalidDataException("Rejected service directory");
        using var json = JsonDocument.Parse(body);
        Console.WriteLine($"PASS directory ({json.RootElement.EnumerateObject().Count()} services)");
        if ((await Fetch(new Uri(map.Api,ServiceDirectory.Startup[0]),true)).Length != 0)
            throw new InvalidDataException("Expected empty acknowledgement");
        using var configs=JsonDocument.Parse(await Fetch(new Uri(map.Api,ServiceDirectory.Startup[1])));
        using var amplitude=JsonDocument.Parse(await Fetch(new Uri(map.Api,ServiceDirectory.Startup[2])));
        if (configs.RootElement.GetArrayLength()==0 || amplitude.RootElement.GetProperty("UseRudderStack").GetBoolean())
            throw new InvalidDataException("Unexpected startup payload");
        Console.WriteLine($"PASS startup endpoints ({configs.RootElement.GetArrayLength()} configs). Managed web requests only.");
    }
}
