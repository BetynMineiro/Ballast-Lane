using System.Security.Cryptography;

namespace Ballast.Application.Services.Auth;

/// <summary>
/// Generates the short codes emailed for email confirmation and password reset: an 8-char string drawn from a
/// 32-symbol unambiguous alphabet (no visually ambiguous characters) for ~10^12 combinations.
/// </summary>
public static class ConfirmationCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKMNPQRTUVWXYZ23467";
    private const int CodeLength = 8;

    public static string Generate()
    {
        var chars = new char[CodeLength];
        Span<byte> buffer = stackalloc byte[CodeLength];
        RandomNumberGenerator.Fill(buffer);
        for (var i = 0; i < CodeLength; i++)
            chars[i] = Alphabet[buffer[i] % Alphabet.Length];
        return new string(chars);
    }

    /// <summary>Uppercased, trimmed form used at hash + lookup time so user-side casing variations match.</summary>
    public static string Normalize(string code) => (code ?? string.Empty).Trim().ToUpperInvariant();
}
