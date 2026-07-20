using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Ballast.CrossCutting.Configurations;

/// <summary>
/// Centralises construction of the HS256 signing + validation keys used by JwtBearer.
/// Symmetric: the same secret signs and validates.
/// </summary>
public static class JwtSigningKeyBuilder
{
    // HS256 requires the HMAC key to match the hash output size — 256 bits / 32 bytes.
    private const int MinSymmetricSecretBytes = 32;

    public static SymmetricSecurityKey CreateSymmetricSigningKey(JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrEmpty(options.SecretKey))
            throw new ArgumentException("Jwt SecretKey is required.", nameof(options));

        var bytes = Encoding.UTF8.GetBytes(options.SecretKey);
        if (bytes.Length < MinSymmetricSecretBytes)
            throw new ArgumentException(
                $"Jwt SecretKey must be at least {MinSymmetricSecretBytes} bytes (got {bytes.Length}). " +
                "Use a longer secret to meet HMAC-SHA256 key-length requirements.",
                nameof(options));

        var key = new SymmetricSecurityKey(bytes);
        if (!string.IsNullOrWhiteSpace(options.SigningKeyId))
            key.KeyId = options.SigningKeyId.Trim();
        return key;
    }

    /// <summary>Builds the SigningCredentials used by <c>JwtTokenService</c> (HS256 + symmetric secret).</summary>
    public static SigningCredentials CreateSigningCredentials(JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new SigningCredentials(CreateSymmetricSigningKey(options), SecurityAlgorithms.HmacSha256);
    }

    /// <summary>Builds the validation key ring used by JwtBearer.</summary>
    public static IReadOnlyList<SecurityKey> CreateValidationKeys(JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var keys = new List<SecurityKey>();

        if (!string.IsNullOrEmpty(options.SecretKey))
            keys.Add(CreateSymmetricSigningKey(options));

        if (keys.Count == 0)
            throw new ArgumentException("JwtOptions must define SecretKey (HS256).", nameof(options));

        return keys;
    }
}
