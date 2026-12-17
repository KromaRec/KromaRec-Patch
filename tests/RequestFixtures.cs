// Managed test signatures only. The nested calls here exercise observer order.
// They do not model or establish the call order inside RecNet.Runtime.
using BestHTTP;
using System.Runtime.CompilerServices;
using Callback = Il2CppSystem.Action<CDMLNBEJKKH,JIOJMFNAIND>;

namespace Il2CppSystem { internal class Action<T,U> {} }
internal class JIOJMFNAIND {}
internal class CDMLNBEJKKH
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static CDMLNBEJKKH GPGHDDABLEF(Il2CppSystem.Uri uri,HTTPMethods method,Callback callback)
        => new CDMLNBEJKKH(uri,method,callback);
    public CDMLNBEJKKH(System.IntPtr pointer) {}
    [MethodImpl(MethodImplOptions.NoInlining)]
    public CDMLNBEJKKH(Il2CppSystem.Uri uri,HTTPMethods method,Callback callback)
        => Value = new FACHPIFDBPF(uri,method,callback);
    internal FACHPIFDBPF Value;
}
internal class FACHPIFDBPF
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public FACHPIFDBPF(Il2CppSystem.Uri uri,HTTPMethods method,Callback callback) => Input = uri;
    public FACHPIFDBPF(Il2CppSystem.Uri uri,HTTPMethods method,object wrong) {}
    internal Il2CppSystem.Uri Input;
}
