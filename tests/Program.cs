using System;
using System.IO;
using System.Linq;
using RecNetPlugin;
using BestHTTP;
using RecNetPlugin.Patches;
using System.Reflection;
using System.Text;
using System.Text.Json;

if (args.Length == 1 && args[0]=="--bench") { Benchmark.RunManaged(); return; }
if (args.Length != 0) { try { await Preflight.Run(args); } catch (Exception ex) { Console.Error.WriteLine($"FAIL {ex.GetBaseException().GetType().Name} {ex.GetBaseException().Message}"); Environment.ExitCode=1; } return; }

foreach (var name in new[]{"net.kromarec.patch.cfg","local-http.cfg","https.cfg","public-https.cfg"})
{
    var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, name));
    string Get(string key) => lines.Single(x => x.StartsWith(key + " =")).Split('=', 2)[1].Trim();
    bool local = bool.Parse(Get("Allow Local HTTP"));
    var uri = Origin.Parse(Get("RecNet NameServer Host"), local);
    if (Get("Photon NameServer") != "192.168.1.219" || Get("Debug") != "false" || Get("Disable Telemetry") != "true" || uri.Host != (name=="public-https.cfg"?"ns.example.org":"ns.rec.test") || local != (name == "local-http.cfg") ||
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
Console.WriteLine("PASS 4 profiles and 13 origin cases");

void Check(bool ok) { if (!ok) throw new Exception("Protocol assertion failed"); }
const string app = "7a6eafd9-8a49-47bd-98da-c743525a3e72";
var prefix = typeof(SendRequestPatch).GetMethod("Prefix", BindingFlags.NonPublic|BindingFlags.Static);
void Send(HTTPRequest req) => prefix.Invoke(null, new object[]{req});
HTTPRequest Discovery(OnRequestFinishedDelegate cb)
{
    var req = new HTTPRequest { Uri = new("https://ns.rec.net:9999/?test=a%2Fb"), Callback = cb };
    Send(req);
    Check(req.DisableCache && req.MaxRedirects == 0 && req.Uri.AbsoluteUri ==
        Plugin.Settings.Discovery.GetLeftPart(UriPartial.Authority) + "/?test=a%2Fb");
    return req;
}
foreach(var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "maps"),"*.json"))
{
    var body = File.ReadAllText(file);
    var api = JsonDocument.Parse(body).RootElement.GetProperty("API").GetString();
    var ns = api.Replace("://api.", file.EndsWith("-3.json") ? "://start." : "://ns.");
    var cfg = Plugin.Settings = new(new Uri(ns),"192.168.1.219",5058,"eu",app);
    if (!cfg.LocalHttp)
    {
        var before = HTTPRequest.Reads;
        var writer = new StringWriter();
        var output = Console.Out;
        int runs = 0;
        try
        {
            Console.SetOut(writer);
            Plugin.Debug.Value=false;
            var silent=Discovery((_,res)=>{Check(res==null);runs++;});
            silent.Callback(silent,null);
            Check(HTTPRequest.Reads==before);
            Plugin.Debug.Value=true;
            var probe=Discovery((_,res)=>{Check(res==null);runs++;});
            probe.CustomCertificateVerifyer = new(2);
            probe.Exception = new(3);
            probe.Callback(probe,null);probe.Callback(probe,null);
            probe.CustomCertificateVerifyer = new(4);
            DiscoveryTls.Snapshot(probe,true);
        }
        finally { Plugin.Debug.Value=true; Console.SetOut(output); }
        var trace=writer.ToString();
        Check(runs==2 && HTTPRequest.Reads==before+3 && SendRequestPatch.Current==null);
        Check(trace.Contains("alternate=on defaultSSL=on custom=native.Test.SamplePolicy manager=native.Test.SamplePolicy sameInstance=yes"));
        Check(trace.Contains("custom=unavailable"));
        Check(trace.Contains("sameInstance=no exception=native.Test.TlsFatalAlert") && !trace.Contains("sensitive-example"));
        Check(!trace.Contains("test=a"));
    }
    var alias=ServiceDirectory.ReadBytes(Encoding.UTF8.GetBytes(body.Replace("://datacollection.","://metrics.")),cfg);
    Check(alias!=null && alias.ServiceCount==(body.Contains("DataCollection") ? 36 : 33));
    Check(body.Contains("DataCollection") ? alias.Collector.Host.StartsWith("metrics.") : alias.Collector==null);
    Check(ServiceDirectory.ReadBytes(Encoding.UTF8.GetBytes(body.Replace(api,api+":")),cfg)==null);
    var response = new HTTPResponse { StatusCode=200, DataAsText=body };
    int calls = 0;
    var request = Discovery((req,res)=>{Check(ReferenceEquals(res,response));calls++;});
    request.Callback(request,response);
    request.Callback(request,response);
    Check(calls == 1 && response.Decodes == 0);
    foreach(var route in ServiceDirectory.Startup)
    {
        var r = new HTTPRequest { Uri = new(api+route), MethodType = route.Contains("gamesight") ? HTTPMethods.Post : HTTPMethods.Get };
        Send(r);
        Check(r.Uri.AbsoluteUri == api+route && r.Callback == null);
    }
    foreach(string bad in new[]{body.Replace(api,"https://wrong.invalid"),body.Replace(api,api+"/path"),body.Replace(api,api+"/"),
        body.Replace(api,api+"/../"),body.Replace(api,api.StartsWith("https")?api.Replace("https:","http:"):api.Replace("http:","https:")),
        body.Replace("\"API\"","\"api\""),"{\"API\":\""+api+"\","+body[1..], "{}"})
        Check(ServiceDirectory.ReadBytes(Encoding.UTF8.GetBytes(bad),cfg)==null);
    var stale=Discovery((_,res)=>Check(res==null));
    var active=Discovery((_,res)=>Check(res!=null));
    active.Callback(active,response);
    stale.Callback(stale,response);
    string Encode(object v)=> Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(v)).TrimEnd('=').Replace('+','-').Replace('/','_');
    long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var token=Encode(new{alg="HS256"})+"."+Encode(new System.Collections.Generic.Dictionary<string,object>{
        ["aud"]=app,["sub"]="23",["exp"]=now+90,["rn.env"]="prod",["kromarec_use"]="photon-realtime"})+".fixture";
    var reply=new HTTPResponse{StatusCode=200,DataAsText=JsonSerializer.Serialize(new{success=true,
        value=new{photonRealtimeAppId=app,photonRegion="eu",photonAuthToken=token}})};
    var match=api.Replace("://api.","://match.");
    var info=new HTTPRequest{Uri=new(match+PhotonTicketCache.ConnectionInfo)};
    Send(info); info.Callback(info,reply);
    Check(Plugin.Tickets.Get(now)?.Parameter216=="token="+token);
    var auth=typeof(TicketAuth).GetMethod("BeforeAuthenticate",BindingFlags.Static|BindingFlags.NonPublic);
    var peer=new GICDPFOMCGN{ServerAddress="192.168.1.219:5058"};
    object[] args2={peer,app,null,false};
    Check(!(bool)auth.Invoke(null,args2));
    peer.IsEncryptionAvailable=true;
    Check((bool)auth.Invoke(null,args2) && ((LCBFGLBDFHG)args2[2]).Parameters=="token="+token);
    var logout=new HTTPRequest{Uri=new(match+"/player/logout"),MethodType=HTTPMethods.Post};
    Send(logout); Check(Plugin.Tickets.Get(now)==null); logout.Callback(logout,null);
    // A previous ticket, in-flight Match response and old directory must all fail closed.
    HTTPRequest Info() => new(){Uri=new(match+PhotonTicketCache.ConnectionInfo)};
    var first=Info(); Send(first); first.Callback(first,reply); Check(Plugin.Tickets.Get(now)!=null);
    var transport=new HTTPResponse{StatusCode=0};
    int failures=0;
    var retry=Discovery((_,res)=>{Check(ReferenceEquals(res,transport)); failures++;});
    Check(Plugin.Tickets.Get(now)==null && SendRequestPatch.Current==null);
    retry.Callback(retry,transport); retry.Callback(retry,transport); Check(failures==1);
    var rejected=Info();Send(rejected);Check(rejected.Callback==null);
    var success=Discovery((_,res)=>Check(res!=null));success.Callback(success,response);
    var redirectedTicket=Info(); Send(redirectedTicket);
    redirectedTicket.RedirectUri=new(api+PhotonTicketCache.ConnectionInfo);
    redirectedTicket.Callback(redirectedTicket,reply);
    Check(Plugin.Tickets.Get(now)==null);
    var errorTicket=Info(); Send(errorTicket);errorTicket.Exception=new(3);
    errorTicket.Callback(errorTicket,reply);Check(Plugin.Tickets.Get(now)==null);
    var late=Info(); Send(late);
    var empty=Discovery((_,res)=>Check(res==null)); empty.Callback(empty,null);
    late.Callback(late,reply);Check(Plugin.Tickets.Get(now)==null && SendRequestPatch.Current==null);
    var moved=Discovery((_,res)=>Check(res==null));moved.Uri=new(api);moved.Callback(moved,response);
    Check(SendRequestPatch.Current==null);
    foreach (var effective in new[]{api,ns+"/unrelated",ns+"/?changed=1",ns+"/#other"})
    {
        var changed=Discovery((_,res)=>Check(res==null));
        changed.RedirectUri=new(effective);changed.Callback(changed,response);
        Check(SendRequestPatch.Current==null);
    }
    var failedExchange=Discovery((_,res)=>Check(res==null));
    failedExchange.Exception=new(3);failedExchange.Callback(failedExchange,response);
    Check(SendRequestPatch.Current==null);
    var absent=Discovery(null);absent.Callback(absent,response);Check(SendRequestPatch.Current==null);
    foreach(int status in new[]{301,401,503}){
        var error=new HTTPResponse{StatusCode=status};
        var failed=Discovery((_,res)=>Check(status==301 ? res==null : ReferenceEquals(error,res)));
        failed.Callback(failed,error);Check(SendRequestPatch.Current==null);
    }
    var incomplete=Discovery((_,res)=>Check(res==null));
    incomplete.Callback(incomplete,new HTTPResponse{StatusCode=200,DataAsText="{}"});
    Check(SendRequestPatch.Current==null);
    // A reentrant retry can finish while the older delegate is being prepared.
    Il2CppInterop.Runtime.DelegateSupport.BeforeFailure = () => {
        Il2CppInterop.Runtime.DelegateSupport.FailConversion = false;
        var newer = Discovery((_,res)=>Check(res==response));
        newer.Callback(newer,response);
    };
    Il2CppInterop.Runtime.DelegateSupport.FailConversion = true;
    try { Discovery(null); throw new Exception("Conversion should fail"); }
    catch(TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) {}
    Il2CppInterop.Runtime.DelegateSupport.BeforeFailure = null;
    Check(SendRequestPatch.Current?.Api == new Uri(api));
    var reentrant = Discovery((_,res)=>{
        Check(res==response);
        var nested=Info(); Send(nested); nested.Callback(nested,reply);
        Check(Plugin.Tickets.Get(now)!=null);
        throw new ApplicationException();
    });
    try {reentrant.Callback(reentrant,response);throw new Exception();}catch(ApplicationException){}
    Check(Plugin.Tickets.Get(now)==null && SendRequestPatch.Current==null);
    var fail=Discovery((_,res)=>throw new ApplicationException());
    try {fail.Callback(fail,response);throw new Exception();}catch(ApplicationException){}
    info=new HTTPRequest{Uri=new(match+PhotonTicketCache.ConnectionInfo)};
    Send(info);Check(info.Callback==null);
}
Console.WriteLine("PASS backend directories, managed callback ordering, invalid origins, simulated Photon argument and logout");

Il2CppInterop.Runtime.DelegateSupport.FailConversion = true;
try { Discovery(null); throw new Exception("Conversion failure ignored"); }
catch(TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) {}
Il2CppInterop.Runtime.DelegateSupport.FailConversion = false;
Il2CppSystem.Uri.RejectApiHttp=true;
Plugin.Settings = new(new Uri("http://ns.rec.test:8080"),"192.168.1.219",5058,"eu",app);
var localBody=File.ReadAllText(Directory.GetFiles(Path.Combine(AppContext.BaseDirectory,"maps"),"minimal-local*.json").Single());
localBody=System.Text.RegularExpressions.Regex.Replace(localBody, @":\d+",":8080");
var badUri=Discovery((_,res)=>Check(res==null));
badUri.Callback(badUri,new HTTPResponse{StatusCode=200,DataAsText=localBody});
Il2CppSystem.Uri.RejectApiHttp=false;
var missing=new HTTPRequest{Uri=new("http://match.rec.test:8080/player/connection-info")};
Send(missing);Check(missing.Callback==null);
Console.WriteLine("PASS failed callback installation and rejected URI prevent ticket capture");

Console.WriteLine("PASS transport failures, status zero, missing callback, origin drift, stale ticket and retry");

Console.WriteLine("PASS debug-only TLS snapshots, failed getters, no exception text and no duplicate callback");

Console.WriteLine("PASS effective URI and residual request exception gates for Discovery and Match");
