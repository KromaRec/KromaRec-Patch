using System;
using System.IO;
using System.Linq;
using RecNetPlugin;

foreach (var name in new[]{"net.kromarec.patch.cfg","local-http.cfg"})
{
    var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, name));
    string Get(string key) => lines.Single(x => x.StartsWith(key + " =")).Split('=', 2)[1].Trim();
    bool local = bool.Parse(Get("Allow Local HTTP"));
    var uri = Origin.Parse(Get("RecNet NameServer Host"), local);
    if (uri.Host != "ns.rec.test" || local != (name == "local-http.cfg") ||
        uri.Port != (local ? 8080 : 443) || Get("Region") != "eu" ||
        Get("Photon NameServer Port") != "5058" || Get("App Id Realtime") != "7a6eafd9-8a49-47bd-98da-c743525a3e72")
        throw new Exception(name);
}
foreach (var bad in new[]{"ftp://ns.rec.test", "http://example.org", "https://a@b.test",
    "https://ns.rec.test/path", "https://ns.rec.test?x", "https://ns.rec.test#x",
    "invalid", "http://ns.rec.test.evil.org", "https://ns.rec.test:0", "http://127.0.0.1"})
{
    try { Origin.Parse(bad, bad != "http://127.0.0.1"); }
    catch (ArgumentException) { continue; }
    throw new Exception(bad);
}
Origin.Parse("http://127.0.0.1:8080", true);
Origin.Parse("http://[::1]:8080", true);
Origin.Parse("https://example.org:8443", false);
Console.WriteLine("PASS 2 profiles and 13 origin cases");
