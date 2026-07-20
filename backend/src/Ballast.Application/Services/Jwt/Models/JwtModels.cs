namespace Ballast.Application.Services.Jwt.Models;

/// <summary>Result of token generation (access + refresh).</summary>
public record TokenResult
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public DateTime AccessTokenExpiresAtUtc { get; init; }
    public DateTime RefreshTokenExpiresAtUtc { get; init; }
}

/// <summary>
/// Result of consuming a refresh token (one-time use). <see cref="ConsumedTokenId"/> is the Id of the token
/// row just marked consumed — callers chain the newly issued token to it via <c>ParentTokenId</c> for reuse detection.
/// </summary>
public sealed record RefreshTokenConsumeResult(Guid UserId, bool RememberMe, Guid ConsumedTokenId);
