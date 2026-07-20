using Ballast.Application.Services.EntityId;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Jwt.Models;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.Services.Auth;

/// <summary>
/// Builds and persists the login response (refresh token save, LoginResponse).
/// Shared by the Login and Refresh use cases to avoid duplicated logic.
/// </summary>
public interface ILoginResponseBuilder
{
    /// <summary>
    /// Saves the refresh token and returns the login response. When
    /// <paramref name="parentTokenId"/> is set (refresh flow), the new token is chained to its predecessor.
    /// </summary>
    Task<LoginResponse> BuildAndPersistAsync(
        ApplicationUser user,
        TokenResult tokenResult,
        string? deviceId,
        string? deviceName,
        bool rememberMe = true,
        Guid? parentTokenId = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Builds and persists the login response. Shared by Login and Refresh use cases.</summary>
public class LoginResponseBuilder(
    IRefreshTokenStore refreshTokenStore,
    IEntityIdGenerator idGenerator) : ILoginResponseBuilder
{
    public async Task<LoginResponse> BuildAndPersistAsync(
        ApplicationUser user,
        TokenResult tokenResult,
        string? deviceId,
        string? deviceName,
        bool rememberMe = true,
        Guid? parentTokenId = null,
        CancellationToken cancellationToken = default)
    {
        var sessionId = idGenerator.NewId();
        var normalizedDeviceId = string.IsNullOrWhiteSpace(deviceId) ? null : deviceId.Trim();
        var normalizedDeviceName = string.IsNullOrWhiteSpace(deviceName) ? null : deviceName.Trim();

        await refreshTokenStore.SaveAsync(
            user.Id,
            tokenResult.RefreshToken,
            tokenResult.RefreshTokenExpiresAtUtc,
            sessionId,
            normalizedDeviceId,
            normalizedDeviceName,
            rememberMe,
            parentTokenId,
            cancellationToken);

        return new LoginResponse(
            tokenResult.AccessToken,
            tokenResult.RefreshToken,
            "Bearer",
            tokenResult.AccessTokenExpiresAtUtc,
            tokenResult.RefreshTokenExpiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            sessionId,
            RequiresPasswordReset: user.MustResetPassword);
    }
}
