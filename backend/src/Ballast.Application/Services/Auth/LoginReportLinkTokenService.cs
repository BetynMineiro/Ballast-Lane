using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Ballast.Application.Services.Auth;

/// <summary>HMAC-signed token binding user + session for the "not me" email link.</summary>
public interface ILoginReportLinkTokenService
{
    bool IsConfigured { get; }
    /// <exception cref="InvalidOperationException">When the signing key is not configured.</exception>
    string CreateToken(Guid userId, Guid sessionId);
    bool TryValidate(string token, out Guid userId, out Guid sessionId);
}

/// <summary>v1 token: base64url(payload).base64url(hmac) where payload = userId|sessionId|expUnix.</summary>
public sealed class LoginReportLinkTokenService(IOptions<LoginNotificationOptions> options) : ILoginReportLinkTokenService
{
    private const char Sep = '|';
    private readonly byte[] _key = BuildKey(options.Value.TokenSigningKey);
    private readonly int _lifetimeHours = options.Value.TokenLifetimeHours <= 0 ? 720 : options.Value.TokenLifetimeHours;

    public bool IsConfigured => _key.Length > 0;

    public string CreateToken(Guid userId, Guid sessionId)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("Login notification token signing key is not configured.");

        var exp = DateTimeOffset.UtcNow.AddHours(_lifetimeHours).ToUnixTimeSeconds();
        var payload = $"{userId:N}{Sep}{sessionId:N}{Sep}{exp}";
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        var sig = HMACSHA256.HashData(_key, payloadBytes);
        return $"{Base64UrlEncode(payloadBytes)}.{Base64UrlEncode(sig)}";
    }

    public bool TryValidate(string token, out Guid userId, out Guid sessionId)
    {
        userId = Guid.Empty;
        sessionId = Guid.Empty;
        if (!IsConfigured || string.IsNullOrWhiteSpace(token))
            return false;

        var parts = token.Trim().Split('.', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
            return false;

        byte[]? payloadBytes = TryBase64UrlDecode(parts[0]);
        byte[]? sigBytes = TryBase64UrlDecode(parts[1]);
        if (payloadBytes == null || sigBytes == null)
            return false;

        var expectedSig = HMACSHA256.HashData(_key, payloadBytes);
        if (expectedSig.Length != sigBytes.Length || !CryptographicOperations.FixedTimeEquals(expectedSig, sigBytes))
            return false;

        var payload = Encoding.UTF8.GetString(payloadBytes);
        var segs = payload.Split(Sep);
        if (segs.Length != 3)
            return false;
        if (!Guid.TryParse(segs[0], out var uid) || !Guid.TryParse(segs[1], out var sid))
            return false;
        if (!long.TryParse(segs[2], out var expUnix))
            return false;
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expUnix)
            return false;

        userId = uid;
        sessionId = sid;
        return true;
    }

    private static byte[] BuildKey(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return [];
        var bytes = Encoding.UTF8.GetBytes(raw.Trim());
        return bytes.Length < 32 ? [] : bytes;
    }

    private static string Base64UrlEncode(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[]? TryBase64UrlDecode(string s)
    {
        try
        {
            var b64 = s.Replace('-', '+').Replace('_', '/');
            switch (b64.Length % 4)
            {
                case 2: b64 += "=="; break;
                case 3: b64 += "="; break;
            }
            return Convert.FromBase64String(b64);
        }
        catch
        {
            return null;
        }
    }
}
