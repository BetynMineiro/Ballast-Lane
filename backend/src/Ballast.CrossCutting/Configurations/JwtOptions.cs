namespace Ballast.CrossCutting.Configurations;

/// <summary>
/// JWT bearer options for token generation and validation. Bind from config ("Jwt" section).
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Stable identifier for the HS256 signing key (JWT <c>kid</c> header).</summary>
    public const string DefaultSigningKeyId = "ballast-hs256-v1";
    public string SigningKeyId { get; set; } = DefaultSigningKeyId;

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 10;

    /// <summary>Refresh token validity in days when the client chose &quot;remember me&quot;. Default 7.</summary>
    public int RefreshTokenExpirationDays { get; set; } = 7;

    /// <summary>Refresh token validity in days when the client did not choose remember me. Default 1.</summary>
    public int RefreshTokenExpirationSessionDays { get; set; } = 1;

    /// <summary>Password reset code validity in minutes. Default 15.</summary>
    public int PasswordResetCodeExpirationMinutes { get; set; } = 15;

    /// <summary>Email confirmation token validity in minutes. Default 15.</summary>
    public int EmailConfirmationExpirationMinutes { get; set; } = 15;
}
