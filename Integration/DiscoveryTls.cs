using System;
using System.Runtime.InteropServices;
using BestHTTP;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace RecNetPlugin;

// The verifier proxy derives directly from Il2CppObjectBase. Its CLR type is
// the interface. Read the class of the live object while holding its wrapper.
internal static class DiscoveryTls
{
    private static string Describe(Il2CppObjectBase value)
    {
        if (value == null) return "null";
        try
        {
            var klass = value.ObjectClass;
            if (klass == IntPtr.Zero) return "unavailable";
            var name = Marshal.PtrToStringUTF8(IL2CPP.il2cpp_class_get_name(klass));
            var ns = Marshal.PtrToStringUTF8(IL2CPP.il2cpp_class_get_namespace(klass));
            if (string.IsNullOrEmpty(name)) return "unavailable";
            var full = string.IsNullOrEmpty(ns) ? name : ns + "." + name;
            if (full.Length > 160) return "unknown";
            foreach (char c in full)
                if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '_' or '+' or '`'))
                    return "unknown";
            return "native." + full;
        }
        catch (Exception) { return "unavailable"; }
        finally { GC.KeepAlive(value); }
    }

    internal static void Snapshot(HTTPRequest request, bool completed)
    {
        if (request == null) return;
        try
        {
            var phase = completed ? "completion" : "dispatch";
            var alternate = request.UseAlternateSSL ? "on" : "off";
            var defaultSsl = HTTPManager.UseAlternateSSLDefaultValue ? "on" : "off";
            var custom = request.CustomCertificateVerifyer;
            var manager = HTTPManager.DefaultCertificateVerifyer;
            var same = custom == null || manager == null ? "unknown" :
                custom.Pointer == manager.Pointer ? "yes" : "no";
            var error = completed ? Describe(request.Exception) : "pending";
            Plugin.Log.LogInfo($"Discovery TLS {phase} alternate={alternate} defaultSSL={defaultSsl} custom={Describe(custom)} manager={Describe(manager)} sameInstance={same} exception={error}");
        }
        catch (Exception) { Plugin.Log.LogWarning("Discovery TLS snapshot unavailable."); }
    }
}
