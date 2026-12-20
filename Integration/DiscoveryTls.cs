using System;
using System.Reflection;
using BestHTTP;

namespace RecNetPlugin;

// Debug-only snapshot of public wrapper properties. No TLS policy or request mutations.
internal static class DiscoveryTls
{
    private static string Read(object target, string name, bool flag = false)
    {
        try
        {
            var owner = target == null ? typeof(HTTPManager) : typeof(HTTPRequest);
            var flags = BindingFlags.Public | (target == null ? BindingFlags.Static : BindingFlags.Instance);
            var property = owner.GetProperty(name, flags);
            if (property?.GetMethod?.IsPublic != true || property.GetIndexParameters().Length != 0)
                return "missing";
            var value = property.GetValue(target);
            if (value == null) return "null";
            if (flag) return value is bool enabled ? (enabled ? "on" : "off") : "unknown";
            // Avoid ToString(), delegate targets, exception messages and request data.
            var type = value.GetType();
            var getType = type.GetMethod("GetIl2CppType", BindingFlags.Public | BindingFlags.Instance,
                null, Type.EmptyTypes, null);
            if (getType?.ReturnType.FullName == "Il2CppSystem.Type")
            {
                var native = getType.Invoke(value, null);
                if (native != null && getType.ReturnType.GetProperty("FullName")?.GetValue(native) is string full)
                    return "native." + Identifier(full);
            }
            return "wrapper." + Identifier(type.FullName);
        }
        catch { return "unavailable"; }
    }

    private static string Identifier(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > 160) return "unknown";
        foreach (char c in name)
            if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '_' or '+' or '`'))
                return "unknown";
        return name;
    }

    internal static void Snapshot(HTTPRequest request, bool completed)
    {
        if (request == null) return;
        try
        {
            string Verifier(object target, string prefix)
            {
                string result = Read(target, prefix + "CertificateVerifyer");
                return result == "missing" ? Read(target, prefix + "CertificateVerifier") : result;
            }
            var phase = completed ? "completion" : "dispatch";
            var alternate = Read(request, "UseAlternateSSL", true);
            var custom = Verifier(request, "Custom");
            var manager = Verifier(null, "Default");
            var validator = Read(request, "CustomServerCertificateValidator");
            var fallback = Read(null, "DefaultServerCertificateValidator");
            var error = completed ? Read(request, "Exception") : "pending";
            Plugin.Log.LogInfo($"Discovery TLS {phase} alternate={alternate} custom={custom} manager={manager} validator={validator} defaultValidator={fallback} exception={error}");
        }
        catch (Exception) { /* Optional reporting must not change completion. */ }
    }
}
