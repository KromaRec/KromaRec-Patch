using System;
using System.Linq;
using System.Reflection;
using Il2CppInterop.Runtime;

namespace RecNetPlugin;

// Optional Unity event. Resolve generated wrappers only in debug mode.
internal static class StartupFrames
{
    private static MethodInfo remove;
    private static object[] listener;
    private static int remaining;

    internal static void Start(Type app = null)
    {
        if (listener != null) return;
        try
        {
            app ??= Type.GetType("UnityEngine.Application, UnityEngine.CoreModule", true);
            var add = app.GetMethod("add_logMessageReceived", BindingFlags.Public | BindingFlags.Static);
            var callback = add.GetParameters()[0].ParameterType;
            remove = app.GetMethod("remove_logMessageReceived", new[] { callback })
                ?? throw new MissingMethodException();
            var logType = callback.GetMethod("Invoke").GetParameters()[2].ParameterType;
            var handler = typeof(StartupFrames).GetMethod(nameof(Observe), BindingFlags.Static | BindingFlags.NonPublic)
                .MakeGenericMethod(logType).CreateDelegate(typeof(Action<,,>).MakeGenericType(typeof(string), typeof(string), logType));
            var convert = typeof(DelegateSupport).GetMethods().Single(m => m.Name == "ConvertDelegate" &&
                m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
            var args = new[] { convert.MakeGenericMethod(callback).Invoke(null, new object[] { handler }) };
            remaining = 10;
            add.Invoke(null, args);
            listener = args;
            Plugin.Log.LogInfo("Unity startup frame capture active.");
        }
        catch (Exception)
        {
            Plugin.Log.LogWarning("Unity startup frames unavailable. Check Player.log.");
        }
    }

    internal static void Stop()
    {
        remaining = 0;
        if (listener == null) return;
        try { remove.Invoke(null, listener); listener = null; }
        catch (Exception) { Plugin.Log.LogWarning("Unity frame listener inactive until restart."); }
    }

    private static void Observe<T>(string message, string stack, T level)
    {
        if (remaining <= 0 || message == null) return;
        var tag = message.Contains("Invalid URI scheme", StringComparison.Ordinal) ? "scheme" :
            message.StartsWith("NullReferenceException", StringComparison.Ordinal) ? "null" :
            message.StartsWith("KeyNotFoundException", StringComparison.Ordinal) ? "key" : null;
        if (tag == null) return;
        --remaining;
        Plugin.Log.LogInfo($"Unity startup {tag} frames: {Names(stack)}");
    }

    // Drop arguments, source paths, exception text and all URI material.
    internal static string Names(string stack)
    {
        if (string.IsNullOrEmpty(stack)) return "unavailable";
        var names = new System.Collections.Generic.List<string>(6);
        foreach (var raw in stack[..Math.Min(stack.Length, 8192)].Split('\n'))
        {
            var line = raw.TrimStart();
            if (line.StartsWith("at ", StringComparison.Ordinal)) line = line[3..];
            int end = line.IndexOf('(');
            if (end < 1 || end > 180) continue;
            var name = line[..end].TrimEnd().Replace(':', '.');
            if (!name.Contains('.') || name.Any(c => !(char.IsLetterOrDigit(c) || c is '_' or '.' or '+' or '`'))) continue;
            names.Add(name);
            if (names.Count == 6) break;
        }
        return names.Count == 0 ? "unavailable" : string.Join(" > ", names);
    }
}
