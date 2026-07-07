using System.Security.Cryptography;

namespace UrlShortenerApi.Services;

/// <summary>
/// Generates short codes from a 62-character alphabet (0-9, a-z, A-Z) using a
/// cryptographically secure RNG. With length 7, that's 62^7 (~3.5 trillion)
/// possible codes, so random-collision probability stays negligible even at scale;
/// the caller (UrlShortenerService) still checks for collisions and retries.
/// </summary>
public sealed class Base62ShortCodeGenerator : IShortCodeGenerator
{
    private const string Alphabet = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public string Generate(int length)
    {
        if (length <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Code length must be positive.");
        }

        Span<byte> randomBytes = stackalloc byte[length];
        RandomNumberGenerator.Fill(randomBytes);

        Span<char> chars = stackalloc char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = Alphabet[randomBytes[i] % Alphabet.Length];
        }

        return new string(chars);
    }
}
