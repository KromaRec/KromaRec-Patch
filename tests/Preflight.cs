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
        bool loopback = args.Length > 1 && args[1] == "--loopback";
        int pos = loopback ? 2 : 1;
        bool tls12 = args.Length > pos && args[pos] == "--tls12";
        if (tls12) pos++;
        string expectedRoot = null;
        if (args.Length != pos)
        {
            if (args.Length != pos+2 || args[pos] != "--expected-root-sha256" ||
                args[pos+1].Length != 64 || !args[pos+1].All(Uri.IsHexDigit))
                throw new ArgumentException("Expected profile [--loopback] [--tls12] [--expected-root-sha256 HEX64]");
            expectedRoot = args[pos+1];
        }
        var lines = File.ReadAllLines(args[0]);
        ClientSettings.CheckUnique(lines);
        string Get(string key) => lines.Select(x=>x.Trim()).Single(x=>x.Split('=',2)[0].Trim()==key).Split('=',2)[1].Trim();
        var ns = Origin.Parse(Get("RecNet NameServer Host"), bool.Parse(Get("Allow Local HTTP")));
        if ((expectedRoot != null || tls12) && ns.Scheme != "https") throw new ArgumentException("TLS options require HTTPS.");
        if (ns.IdnHost == "ns.example.org") throw new ArgumentException("Replace the example domain before testing.");
        var settings = new ClientSettings(ns, Get("Photon NameServer"), int.Parse(Get("Photon NameServer Port")),
            Get("Region"), Get("App Id Realtime"));
        using var handler = new SocketsHttpHandler { AllowAutoRedirect=false, UseCookies=false, UseProxy=false };
        if (tls12)
        {
            Console.WriteLine("Standalone TLS 1.2 comparison. OS validation remains enabled.");
            handler.SslOptions.EnabledSslProtocols = System.Security.Authentication.SslProtocols.Tls12;
        }
        handler.SslOptions.CertificateRevocationCheckMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.Online;
        handler.SslOptions.RemoteCertificateValidationCallback = (_,cert,chain,errors) =>
            TlsReport.Validate(cert,chain,errors,expectedRoot);
        if (loopback)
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
