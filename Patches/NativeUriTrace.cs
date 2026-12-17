using System;
using System.Reflection;
using System.Threading;
using BestHTTP;
using HarmonyLib;

namespace RecNetPlugin.Patches;

// Opt-in observation of only the three supplied 20230414 signatures.
// No replacement arguments, native pointer capture, request bodies or raw URLs.
internal static class NativeUriTrace
{
    private static volatile bool enabled;
    private static int count, sequence;
    private const int Limit = 48;
    internal static MethodBase[] Resolve(Assembly assembly)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Instance;
        var request = assembly.GetType("CDMLNBEJKKH", true);
        var other = assembly.GetType("FACHPIFDBPF", true);
        var response = assembly.GetType("JIOJMFNAIND", true);
        var factory = Array.FindAll(request.GetMethods(flags), method =>
            method.Name == "GPGHDDABLEF" && method.ReturnType == request &&
            !method.ContainsGenericParameters && Match(method,request,response));
        if (factory.Length != 1) throw new MissingMethodException();
        ConstructorInfo Constructor(Type type)
        {
            var exact = Array.FindAll(type.GetConstructors(flags), c => Match(c,request,response));
            if (exact.Length != 1) throw new MissingMethodException();
            return exact[0];
        }
        return new MethodBase[] {factory[0],Constructor(request),Constructor(other)};
    }

    private static bool Match(MethodBase target, Type request, Type response)
    {
        var p = target.GetParameters();
        if (p.Length != 3 || p[0].ParameterType != typeof(Il2CppSystem.Uri) ||
            p[1].ParameterType != typeof(HTTPMethods)) return false;
        var callback = p[2].ParameterType;
        if (!callback.IsGenericType || callback.GetGenericTypeDefinition().FullName != "Il2CppSystem.Action`2")
            return false;
        var args = callback.GetGenericArguments();
        return args[0] == request && args[1] == response;
    }

    internal static void Install()
    {
        var observer = new Harmony("net.kromarec.patch.uri-trace");
        try
        {
            var targets = Resolve(Assembly.Load("RecNet.Runtime"));
            foreach (var target in targets)
                observer.Patch(target, new HarmonyMethod(typeof(NativeUriTrace),nameof(Enter)),
                    new HarmonyMethod(typeof(NativeUriTrace),nameof(Exit)));
            enabled = true;
            Write("installed targets=3");
        }
        catch (Exception)
        {
            enabled = false;
            try { observer.UnpatchSelf(); } catch (Exception) { }
            Plugin.Log.LogWarning("[KR-URI] unavailable");
        }
    }

    internal static void Callback(string stage, long generation)
    {
        if (enabled) Write($"callback={stage} generation={generation}");
    }

    private static string Stage(MethodBase method) => !method.IsConstructor ? "factory" :
        method.DeclaringType.Name == "CDMLNBEJKKH" ? "CD-ctor" : "FA-ctor";

    private static void Enter(MethodBase __originalMethod, Il2CppSystem.Uri __0, HTTPMethods __1, out int __state)
    {
        __state = 0;
        if (!enabled || Volatile.Read(ref count) >= Limit) return;
        try
        {
            int id = Interlocked.Increment(ref count);
            if (id > Limit) return;
            __state = id;
            string verb = __1 == HTTPMethods.Get ? "GET" : __1 == HTTPMethods.Post ? "POST" : "other";
            var map = SendRequestPatch.Current;
            Write($"enter={Stage(__originalMethod)} id={id} method={verb} {Describe(__0,map)}");
        }
        catch (Exception) { Write("read-failed"); }
    }

    private static void Exit(int __state)
    {
        if (__state > 0) Write($"return={__state}");
    }

    private static void Write(string line)
    {
        try { Plugin.Log.LogInfo($"[KR-URI] seq={Interlocked.Increment(ref sequence)} thread={Environment.CurrentManagedThreadId} {line}"); }
        catch (Exception) { }
    }

    internal static string Describe(Il2CppSystem.Uri uri, ServiceDirectory map)
    {
        if (uri == null) return "input=null";
        bool absolute = uri.IsAbsoluteUri;
        string original = uri.OriginalString ?? "";
        int end = original.IndexOfAny(new[]{'?','#'});
        string bare = end < 0 ? original : original.Substring(0,end);
        string path = absolute ? uri.AbsolutePath : bare;
        string route = Route(path);
        string shape = bare.Length == 0 ? "empty" : bare.Contains("://") ?
            (bare.IndexOf("://",StringComparison.Ordinal) == bare.LastIndexOf("://",StringComparison.Ordinal) ? "authority" : "multiple") :
            bare.StartsWith("/") ? "rooted" : "other";
        string info = $"absolute={absolute} path={route} original={shape} suffix={end >= 0}";
        if (!absolute) return info;
        var host = uri.Host;
        string label = host == "api.rec.test" || host == "datacollection.rec.test" || host == "ns.rec.test" ?
            host : host == map?.Api.Host ? "API" : host == map?.Collector?.Host ? "DataCollection" : "other";
        string scheme = uri.Scheme is "http" or "https" ? uri.Scheme : "other";
        bool parsed = Uri.TryCreate(original,UriKind.Absolute,out var managed);
        bool agree = parsed && managed.Scheme == uri.Scheme && managed.Host == host &&
            managed.Port == uri.Port && managed.AbsolutePath == path;
        var expected = route == "/data/event" ? map?.Collector : route == "other" ? null : map?.Api;
        string match = expected == null ? "unknown" :
            expected.Scheme == uri.Scheme && expected.Host == host && expected.Port == uri.Port ? "yes" : "no";
        return $"{info} scheme={scheme} host={label} port={uri.Port} managedAgree={agree} originMatch={match} canonical={original == uri.AbsoluteUri}";
    }

    private static string Route(string path)
    {
        if (string.IsNullOrEmpty(path)) return "empty";
        string rooted = path.StartsWith("/") ? path : "/" + path;
        if (rooted == "/data/event") return rooted;
        foreach (var route in ServiceDirectory.Startup)
        {
            if (rooted == route) return route;
            if (rooted == "/" + route || rooted == "/api" + route) return "duplicate";
        }
        return "other";
    }
}
