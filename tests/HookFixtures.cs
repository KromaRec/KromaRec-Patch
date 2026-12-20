// Managed test doubles for exercising callback ordering and argument substitution.
// These types are compiled only into ProtocolChecks.
using System;
using System.Reflection;

namespace BestHTTP {
    internal class HTTPManager {
#if !LOADER_API_CHECK
        public static bool UseAlternateSSLDefaultValue => true;
        public static readonly Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase DefaultCertificateVerifyer = new(1);
#endif
        public static void SendRequest(HTTPRequest request) => SendRequestImpl(request);
        internal static void SendRequestImpl(HTTPRequest request) { }
    }
    internal enum HTTPMethods { Get, Post }
    internal class HTTPRequest {
#if !LOADER_API_CHECK
        public static int Reads;
        public bool UseAlternateSSL { get { Reads++; return true; } }
        public Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase CustomCertificateVerifyer = new(1);
        public Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase Exception;
        public Il2CppSystem.Uri RedirectUri;
        public Il2CppSystem.Uri CurrentUri => RedirectUri ?? Uri;
#endif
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
#if !LOADER_API_CHECK
    internal class Type { public string FullName => "Test.SamplePolicy"; }
#endif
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
    internal class Harmony { public Harmony(string id) {} public void UnpatchSelf() {} public void Patch(MethodBase target, HarmonyMethod prefix, HarmonyMethod postfix=null) {} }
}
namespace Il2CppInterop.Runtime.InteropTypes {
    internal class Il2CppObjectBase {
        public IntPtr Pointer { get; }
        public IntPtr ObjectClass => Pointer;
        internal Il2CppObjectBase(int id) { Pointer = new IntPtr(id); }
        public override string ToString() => "sensitive-example";
    }
}
namespace Il2CppInterop.Runtime {
    internal static class IL2CPP {
        // Process-lifetime metadata, as in the actual runtime.
        static readonly IntPtr ns = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8("Test");
        static readonly IntPtr policy = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8("SamplePolicy");
        static readonly IntPtr error = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8("TlsFatalAlert");
        public static IntPtr il2cpp_class_get_namespace(IntPtr klass) => ns;
        public static IntPtr il2cpp_class_get_name(IntPtr klass) => klass.ToInt32() switch {
            1 or 2 => policy, 3 => error, _ => throw new InvalidOperationException("sensitive-example")
        };
    }
    internal class DelegateSupport {
        public static bool FailConversion;
        public static Action BeforeFailure;
        public static T ConvertDelegate<T>(Delegate callback) where T : Delegate
        {
            if (FailConversion) { BeforeFailure?.Invoke(); throw new InvalidOperationException("private-marker"); }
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
        internal static class Debug { public static bool Value = true; }
        internal static class Log {
            internal static void LogWarning(string text) => Console.WriteLine(text);
            internal static void LogInfo(string text) => Console.WriteLine(text);
        }
    }
}
#endif
