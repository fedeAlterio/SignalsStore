using System.Security.Cryptography;
using System.Text;

namespace SignalStore.AspNetCore.Access;

public union ApiAccess(OpenAccess, BearerTokenAccess);

public sealed record OpenAccess
{
    public static OpenAccess Instance { get; } = new();
}

public sealed class BearerTokenAccess
{
    readonly byte[] _hashOfTheToken;

    BearerTokenAccess(string token)
    {
        _hashOfTheToken = HashOf(token);
    }

    public static BearerTokenAccess Create(string token) =>
        string.IsNullOrWhiteSpace(token)
            ? throw new ArgumentException("The access token of SignalStore is empty: set a token, or remove the setting to leave the API open.", nameof(token))
            : new BearerTokenAccess(token);

    public bool Accepts(string token) => CryptographicOperations.FixedTimeEquals(HashOf(token), _hashOfTheToken);

    static byte[] HashOf(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
