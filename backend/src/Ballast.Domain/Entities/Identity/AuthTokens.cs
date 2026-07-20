namespace Ballast.Domain.Entities.Identity;

/// <summary>
/// Refresh token for JWT refresh flow. Stored per user; consumed once.
/// Each token has a SessionId and optional device info for "my sessions" and revoke.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    /// <summary>Identifies this session for list/revoke. Generated per login/refresh.</summary>
    public Guid SessionId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool Consumed { get; set; }
    public string? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public DateTime? LastActiveAtUtc { get; set; }

    /// <summary>Whether this session uses the long-lived refresh policy (true) or the shorter "session" policy (false).</summary>
    public bool RememberMe { get; set; } = true;

    /// <summary>
    /// Identifier of the token this one was rotated from. Null for a fresh login. Enables OAuth 2.1
    /// refresh-token-reuse detection to traverse the ancestry/descendency of a compromised token and revoke the family.
    /// </summary>
    public Guid? ParentTokenId { get; set; }

    /// <summary>Optional navigation to the parent token in the rotation chain.</summary>
    public RefreshToken? Parent { get; set; }
}

/// <summary>One-time code for password reset (sent by email). Short expiration (e.g. 15 min).</summary>
public class PasswordResetCode
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool Consumed { get; set; }
}

/// <summary>One-time token for email confirmation (sent after registration). Stored hashed.</summary>
public class EmailConfirmationToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool Consumed { get; set; }
}
