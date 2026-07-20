using System.Security.Cryptography;
using System.Text;

namespace Ballast.CrossCutting.Security;

/// <summary>
/// Shared hashing for tokens and one-time codes (refresh tokens, email confirmation, password reset).
/// Used by auth token/code stores to avoid storing plain text.
/// </summary>
public static class TokenHasher
{
    /// <summary>Returns SHA256 hash of the trimmed value as uppercase hex string.</summary>
    public static string Hash(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(trimmed));
        return Convert.ToHexString(bytes);
    }
}
