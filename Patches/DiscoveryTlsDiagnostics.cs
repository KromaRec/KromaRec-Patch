using System;
using System.Runtime.InteropServices;
using BestHTTP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace RecNetPlugin.Patches;

internal static class DiscoveryTlsDiagnostics
{
    private static void ObserveDiscoveryTime(Il2CppSystem.Uri __0, bool __result)
    {
        if (!Plugin.Debug.Value) return;
        try
        {
            if (__0 != null && __0.IsAbsoluteUri &&
                string.Equals(__0.Host, Plugin.Settings.Discovery.Host, StringComparison.OrdinalIgnoreCase))
                Plugin.Log.LogInfo(__result ? "TLS discovery time=True" : "TLS discovery time=False");
        }
        catch (Exception)
        {
            Plugin.Log.LogWarning("TLS time result unavailable.");
        }
    }

    private static void ObserveDiscoveryRequest(Il2CppSystem.Uri __0, bool __result)
    {
        if (!Plugin.Debug.Value) return;
        try
        {
            if (__0 != null && __0.IsAbsoluteUri &&
                string.Equals(__0.Host, Plugin.Settings.Discovery.Host, StringComparison.OrdinalIgnoreCase))
                Plugin.Log.LogInfo(__result ? "TLS discovery request=True" : "TLS discovery request=False");
        }
        catch (Exception)
        {
            Plugin.Log.LogWarning("TLS request result unavailable.");
        }
    }

    internal static void Install(Harmony harmony)
    {
        try
        {
            var target = AccessTools.DeclaredMethod(typeof(Org.BouncyCastle.Crypto.Tls.TimeValidVerifyer), "IsValid",
                new[] { typeof(Il2CppSystem.Uri), typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<BestHTTP.SecureProtocol.Org.BouncyCastle.Asn1.X509.X509CertificateStructure>) });
            if (target == null || target.IsStatic || target.ReturnType != typeof(bool))
                throw new MissingMethodException();
            harmony.Patch(target, postfix: new HarmonyMethod(typeof(DiscoveryTlsDiagnostics), nameof(ObserveDiscoveryTime)));
            Plugin.Log.LogInfo("TLS time observer installed.");
        }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"TLS time observer unavailable ({error.GetType().Name}).");
        }

        try
        {
            var target = AccessTools.DeclaredMethod(typeof(EKAKCHPEMEJ).Assembly.GetType("EKAKCHPEMEJ+LJBCIDKNONH", true), "IsValid",
                new[] { typeof(Il2CppSystem.Uri), typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<BestHTTP.SecureProtocol.Org.BouncyCastle.Asn1.X509.X509CertificateStructure>) });
            if (target == null || target.IsStatic || target.ReturnType != typeof(bool))
                throw new MissingMethodException();
            harmony.Patch(target, postfix: new HarmonyMethod(typeof(DiscoveryTlsDiagnostics), nameof(ObserveDiscoveryRequest)));
            Plugin.Log.LogInfo("TLS request observer installed.");
        }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"TLS request observer unavailable ({error.GetType().Name}).");
        }

        try
        {
            var target = AccessTools.DeclaredMethod(typeof(EKAKCHPEMEJ), "MEEELJJBJIP",
                new[] { typeof(IBPKDJLFBHM.MCFHHMMIEHP), typeof(string) });
            if (target == null || !target.IsStatic || target.ReturnType != typeof(void))
            {
                Plugin.Log.LogWarning("TLS report observer unavailable.");
                return;
            }
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(DiscoveryTlsDiagnostics), nameof(ObserveCertificateReport)));
            Plugin.Log.LogInfo("TLS report observer installed.");
        }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"TLS report observer unavailable ({error.GetType().Name}).");
        }
    }

    private static void ObserveCertificateReport(IBPKDJLFBHM.MCFHHMMIEHP __0)
    {
        if (Plugin.Debug.Value)
        {
            Plugin.Log.LogInfo($"TLS report code={(int)__0}");
        }
    }

    private static string VerifierLabel(object verifier)
    {
        if (verifier is null) return "none";
        if (verifier is not Il2CppObjectBase wrapper) return "unknown";
        var klass = IL2CPP.il2cpp_object_get_class(wrapper.Pointer);
        if (klass == IntPtr.Zero) return "unknown";
        return Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass)) switch
        {
            "LJBCIDKNONH" => "LJBCIDKNONH",
            "TimeValidVerifyer" => "TimeValidVerifyer",
            "AlwaysValidVerifyer" => "AlwaysValidVerifyer",
            _ => "other"
        };
    }

    internal static void LogVerifiers(HTTPRequest request)
    {
        try
        {
            var custom = VerifierLabel(request.CustomCertificateVerifyer);
            var global = VerifierLabel(HTTPManager.DefaultCertificateVerifyer);
            Plugin.Log.LogInfo($"Discovery TLS verifiers: request={custom} default={global}");
        }
        catch (Exception error)
        {
            Plugin.Log.LogWarning($"Discovery TLS verifiers: unavailable ({error.GetType().Name})");
        }
    }
}
