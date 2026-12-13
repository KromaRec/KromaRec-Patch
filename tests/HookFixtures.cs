// Managed test doubles for exercising callback ordering and argument substitution.
// These types are compiled only into ProtocolChecks.
using System;
using System.Reflection;

namespace BestHTTP {
    internal class HTTPManager {
        public static void SendRequest(HTTPRequest request) => SendRequestImpl(request);
        internal static void SendRequestImpl(HTTPRequest request) { }
    }
    internal enum HTTPMethods { Get, Post }
    internal class HTTPRequest {
        public Il2CppSystem.Uri Uri;
        public HTTPMethods MethodType { get; set; }
        public int MaxRedirects = 5;
        public bool DisableCache;
        public OnRequestFinishedDelegate Callback;
    }
    internal class HTTPResponse
    {
        public int StatusCode { get; set; }
#if LOADER_API_CHECK
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte> Data { get; set; }
        public string DataAsText { get; set; }
#else
        public byte[] Data { get; set; }
        public int Decodes { get; private set; }
        public string DataAsText
        {
            get { Decodes++; return System.Text.Encoding.UTF8.GetString(Data); }
            set { Data = System.Text.Encoding.UTF8.GetBytes(value); }
        }
#endif
    }
#if LOADER_API_CHECK
    internal class OnRequestFinishedDelegate : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        public OnRequestFinishedDelegate(IntPtr ptr) : base(ptr) { }
        public void Invoke(HTTPRequest req, HTTPResponse resp) => throw new NotSupportedException();
    }
#else
    internal delegate void OnRequestFinishedDelegate(HTTPRequest req, HTTPResponse resp);
#endif
}
namespace Il2CppSystem {
    internal sealed class Uri : System.Uri
    {
        public static bool RejectApiHttp { get; set; }
        public Uri(string s) : base(s, UriKind.RelativeOrAbsolute)
        {
            if (RejectApiHttp && s.StartsWith("http://api.rec.test:8080/", StringComparison.Ordinal))
                throw new UriFormatException("Invalid URI scheme");
        }
    }
}
#if !LOADER_API_CHECK
namespace HarmonyLib {
    internal class HarmonyPatch : Attribute { public HarmonyPatch(Type t, string n, params Type[] args) {} }
    internal class HarmonyPostfix : Attribute {}
    internal class HarmonyMethod { public HarmonyMethod(Type type, string name) {} }
    internal class Harmony { public void Patch(MethodInfo target, HarmonyMethod prefix) {} }
}
namespace Il2CppInterop.Runtime {
    internal class DelegateSupport {
        public static bool FailConversion;
        public static T ConvertDelegate<T>(Delegate callback) where T : Delegate
        {
            if (FailConversion) throw new InvalidOperationException("private-marker");
            return callback is T typed ? typed : (T)callback.Method.CreateDelegate(typeof(T), callback.Target);
        }
    }
}
#endif
internal class HPEENKELKDJ
{
    public Photon.Realtime.AppSettings MGKINLFMJLB() => new();
}
namespace Photon.Realtime {
    public class AppSettings {
        public string AppIdRealtime, FixedRegion, Server;
        public int Port;
        public bool UseNameServer;
        public ExitGames.Client.Photon.ConnectionProtocol Protocol;
    }
}
#if !LOADER_API_CHECK
namespace RecNetPlugin {
    internal static class Plugin {
        internal static ClientSettings Settings;
        internal static readonly PhotonTicketCache Tickets = new();
        internal static class Debug { public static bool Value; }
        internal static class Log {
            internal static void LogWarning(string text) => Console.WriteLine(text);
            internal static void LogInfo(string text) => Console.WriteLine(text);
        }
    }
}
#endif
#if !LOADER_API_CHECK
internal static class UnityLogFixture
{
    internal static Action<string, string, int> Listener;
    public static void add_logMessageReceived(Action<string, string, int> handler) => Listener += handler;
    public static void remove_logMessageReceived(Action<string, string, int> handler) => Listener -= handler;
}
#endif
namespace Analytics { internal class NamespaceCollision {} }
namespace UnityEngine.Analytics {
    internal static class PerformanceReporting
    {
        internal static bool Decline { get; set; }
        internal static bool Unavailable { get; set; }
        private static bool state;
        public static bool enabled
        {
            get => state;
            set
            {
                if (Unavailable) throw new MissingMethodException();
                if (!Decline) state = value;
            }
        }
    }
    internal static class Analytics {
        public static bool enabled { get; set; }
        public static bool deviceStatsEnabled { get; set; }
        public static bool limitUserTracking { get; set; }
    }
}

#if !LOADER_API_CHECK
// Synthetic Cecil input only. This is not a proposed native signature.
internal class CDMLNBEJKKH { public CDMLNBEJKKH(string example) {} }
#endif
