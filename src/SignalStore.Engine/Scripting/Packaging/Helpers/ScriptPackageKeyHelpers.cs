using System.Security.Cryptography;
using System.Text;

namespace SignalStore.Engine.Scripting.Packaging.Helpers;

public static class ScriptPackageKeyHelpers
{
    const int BytesOfAGuid = 16;

    public static string RequestKeyOf(params ReadOnlySpan<string> partsThatIdentifyTheScript) =>
        Convert.ToHexString(HashOf(partsThatIdentifyTheScript));

    public static Guid PackageIdOf(params ReadOnlySpan<string> partsThatIdentifyThePackage) =>
        new(HashOf(partsThatIdentifyThePackage).AsSpan(0, BytesOfAGuid));

    public static string Joined(this IEnumerable<Type> types) => string.Join(',', types.Select(static type => type.FullName));

    public static string Joined<T>(this IEnumerable<T> values) => string.Join(',', values);

    static byte[] HashOf(ReadOnlySpan<string> parts) => SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', parts)));
}
