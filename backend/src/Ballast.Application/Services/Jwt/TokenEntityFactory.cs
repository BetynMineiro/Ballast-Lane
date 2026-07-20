using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.Services.Jwt;

/// <summary>Creates token/code entities for storage. Used by adapter store implementations to avoid duplication.</summary>
public static class TokenEntityFactory
{
    public static RefreshToken CreateRefreshToken(
        Guid id,
        Guid userId,
        Guid sessionId,
        string tokenHash,
        DateTime expiresAtUtc,
        DateTime createdAtUtc,
        string? deviceId,
        string? deviceName,
        bool rememberMe = true,
        Guid? parentTokenId = null)
    {
        return new RefreshToken
        {
            Id = id,
            UserId = userId,
            SessionId = sessionId,
            TokenHash = tokenHash,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAtUtc = createdAtUtc,
            Consumed = false,
            DeviceId = string.IsNullOrWhiteSpace(deviceId) ? null : deviceId.Trim(),
            DeviceName = string.IsNullOrWhiteSpace(deviceName) ? null : deviceName.Trim(),
            LastActiveAtUtc = createdAtUtc,
            RememberMe = rememberMe,
            ParentTokenId = parentTokenId
        };
    }

    public static EmailConfirmationToken CreateEmailConfirmationToken(Guid id, Guid userId, string tokenHash, DateTime expiresAtUtc, DateTime createdAtUtc) => new()
    {
        Id = id,
        UserId = userId,
        TokenHash = tokenHash,
        ExpiresAtUtc = expiresAtUtc,
        CreatedAtUtc = createdAtUtc,
        Consumed = false
    };

    public static PasswordResetCode CreatePasswordResetCode(Guid id, Guid userId, string codeHash, DateTime expiresAtUtc, DateTime createdAtUtc) => new()
    {
        Id = id,
        UserId = userId,
        CodeHash = codeHash,
        ExpiresAtUtc = expiresAtUtc,
        CreatedAtUtc = createdAtUtc,
        Consumed = false
    };
}
