using Ballast.Application.Services.Jwt.Models;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.Services.Jwt.Interfaces;

/// <summary>Generates JWT access tokens (with roles embedded) and opaque refresh tokens.</summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Generates an access token and refresh token. <paramref name="roles"/> are embedded so authorization
    /// works without a role lookup. When <paramref name="rememberMe"/> is false, the refresh token uses the shorter TTL.
    /// </summary>
    TokenResult GenerateToken(ApplicationUser user, IEnumerable<string>? roles = null, bool rememberMe = true);
}

/// <summary>
/// Stores and validates refresh tokens. Supports session identity (SessionId, DeviceId) for revoke and
/// OAuth 2.1 reuse detection via the ParentTokenId rotation chain.
/// </summary>
public interface IRefreshTokenStore
{
    Task SaveAsync(Guid userId, string refreshToken, DateTime expiresAtUtc, Guid sessionId, string? deviceId = null, string? deviceName = null, bool rememberMe = true, Guid? parentTokenId = null, CancellationToken cancellationToken = default);

    /// <summary>Returns user and remember-me flag if the token is valid and not expired; then invalidates it (one-time use).</summary>
    Task<RefreshTokenConsumeResult?> ConsumeAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<bool> RevokeBySessionIdAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>True when the user has a token for <paramref name="deviceId"/> in a session other than <paramref name="excludeSessionId"/> (recognized device). False when deviceId is null/empty.</summary>
    Task<bool> HasOtherDeviceSessionAsync(Guid userId, string? deviceId, Guid excludeSessionId, CancellationToken cancellationToken = default);
}
