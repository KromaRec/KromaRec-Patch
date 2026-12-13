using System;
using System.IO;
using BepInEx.Configuration;
using RecNetPlugin;

bool validate = args.Length == 2 && args[1] == "--validate";
var temporary = Path.GetTempFileName();
try
{
    ClientSettings.CheckUnique(File.ReadLines(args[0]));
    File.Copy(args[0], temporary, true);
    var config = new ConfigFile(temporary, false) { SaveOnConfigSet = false };
    bool development = Path.GetFileName(args[0]) is "local-http.cfg" or "net.kromarec.patch.cfg";
    bool samePort = Path.GetFileName(args[0]) == "https-8080.cfg";
    bool debug = development || samePort;
    if (!validate && (!config.Bind("General", "Enabled", false).Value ||
        config.Bind("General", "Debug", !debug).Value != debug))
        throw new Exception("General flags were not parsed from the example.");
    var settings = ClientSettings.Parse(
        config.Bind("Backend", "BaseUrl", "").Value,
        config.Bind("Backend", "MatchUrl", "").Value,
        config.Bind("Photon", "NameServerHost", "").Value,
        config.Bind("Photon", "NameServerPort", 0).Value,
        config.Bind("Photon", "Region", "").Value,
        config.Bind("Photon", "RealtimeAppId", "").Value);
    if (!validate && (settings.AppId != "7a6eafd9-8a49-47bd-98da-c743525a3e72" ||
        (samePort && (settings.Discovery.AbsoluteUri != "https://ns.rec.test:8080/" ||
            settings.Match?.AbsoluteUri != "https://match.rec.test:8080/")) ||
        (development && (!settings.LocalHttp || settings.Match != null)) ||
        (Path.GetFileName(args[0]) == "https.cfg" && settings.LocalHttp) ||
        (Path.GetFileName(args[0]) == "local-tls-services.cfg" && !settings.LocalTlsServices)))
        throw new Exception("Unexpected transport, match pin or RealtimeAppId.");
    if (!validate && !config.Bind("Analytics", "DisableTelemetry", false).Value)
        throw new Exception("Telemetry opt-out missing from example.");
    if (!validate && (settings.NameServer != "192.168.1.219" || settings.NamePort != 5058 || settings.Region != "eu"))
        throw new Exception("Photon defaults differ from the example.");
    if (validate)
        Console.WriteLine("CONFIG_VALID");
    else Console.WriteLine("PASS: BepInEx 6.0.0-pre.2 ConfigFile parsed the shipped example.");
}
catch (Exception) when (validate)
{
    Console.WriteLine("CONFIG_INVALID");
    return 1;
}
finally
{
    File.Delete(temporary);
}
return 0;
