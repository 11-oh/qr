using System.Security.Cryptography;
using System.Text;

/// <summary>Random, unguessable card ids: 12 base-62 characters (about 71 bits).</summary>
public static class CardId
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public static string New()
    {
        Span<char> chars = stackalloc char[12];
        for (var i = 0; i < chars.Length; i++)
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(chars);
    }
}

/// <summary>
/// The private "manage" token that lets a creator delete a card. Only its SHA-256 is stored.
/// </summary>
public static class ManageToken
{
    public static string New() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    public static bool Matches(string token, byte[] hash) =>
        CryptographicOperations.FixedTimeEquals(Hash(token), hash);
}
