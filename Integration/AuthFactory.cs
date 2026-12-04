using System;
using System.Linq;
using System.Reflection;

namespace RecNetPlugin;

// Generated getter and backing-field properties can alias the same native field.
// Exercise the SDK's query encoder with public markers before giving it a credential.
internal sealed class AuthFactory
{
    private readonly ConstructorInfo constructor;
    private readonly MethodInfo add;
    private readonly PropertyInfo authType;

    internal AuthFactory(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        constructor = type.GetConstructor(new[] { typeof(string) }) ??
            throw new MissingMethodException(type.Name, ".ctor(string)");
        var properties = type.GetProperties(flags).Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToArray();
        add = type.GetMethods(flags).Single(m => m.ReturnType == typeof(void) &&
            m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(string),typeof(string) }));
        var sample = constructor.Invoke(new object[] { "kr_subject" });
        add.Invoke(sample, new object[] { "kr_key", "kr value" });
        bool Has(string value) => properties.Any(p => p.PropertyType == typeof(string) && Equals(p.GetValue(sample), value));
        if (!Has("kr_subject") || !(Has("kr_key=kr%20value") || Has("kr_key=kr+value")))
            throw new InvalidOperationException("Photon query encoder readback failed.");
        var candidates = properties.Where(p => p.CanWrite && p.PropertyType.IsEnum &&
            Enum.GetUnderlyingType(p.PropertyType) == typeof(byte) &&
            Convert.ToByte(p.GetValue(sample)) == 255 && Enum.IsDefined(p.PropertyType, (byte)0)).ToArray();
        if (candidates.Length == 0 || candidates.Select(p => p.PropertyType).Distinct().Count() != 1)
            throw new MissingMemberException("Photon custom authentication type");
        authType = candidates[0];
        authType.SetValue(sample, Enum.ToObject(authType.PropertyType, 0));
        if (candidates.Any(p => Convert.ToByte(p.GetValue(sample)) != 0))
            throw new InvalidOperationException("Ambiguous Photon authentication type.");
    }

    internal object Create(PhotonTicketCache.Credential ticket)
    {
        var auth = constructor.Invoke(new object[] { ticket.Subject });
        authType.SetValue(auth, Enum.ToObject(authType.PropertyType, 0));
        ticket.AddCustomParameter((key, value) => add.Invoke(auth, new object[] { key, value }));
        return auth;
    }
}
