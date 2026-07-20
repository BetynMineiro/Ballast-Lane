using Ballast.Application.CurrentUserContext;
using Ballast.Application.Services.Jwt.Interfaces;

namespace Ballast.Application.UserCases.Auth.Logout;

/// <summary>Body for POST logout: the session to revoke server-side.</summary>
public record LogoutRequest
{
    public Guid SessionId { get; init; }
}

/// <summary>Revokes the current user's refresh token for the given session (sign out this device).</summary>
public interface ILogoutUseCase
{
    Task ExecuteAsync(Guid sessionId, CancellationToken cancellationToken = default);
}

/// <summary>Revokes the refresh token behind <paramref name="sessionId"/> for the authenticated user. No-op when unauthenticated.</summary>
public class LogoutUseCase(ICurrentUserContext currentUser, IRefreshTokenStore refreshTokenStore) : ILogoutUseCase
{
    public async Task ExecuteAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId;
        if (userId == null)
            return;
        await refreshTokenStore.RevokeBySessionIdAsync(userId.Value, sessionId, cancellationToken);
    }
}
