using Microsoft.AspNetCore.Identity;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Notifications;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Auth.Sessions;

public class ReportUnauthorizedSessionFromLinkUseCase(
    ILoginReportLinkTokenService tokenService,
    IRefreshTokenStore refreshTokenStore,
    INotificationService notificationService,
    UserManager<ApplicationUser> userManager) : IReportUnauthorizedSessionFromLinkUseCase
{
    public async Task<ReportUnauthorizedFromLinkResult> ExecuteAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!tokenService.TryValidate(token.Trim(), out var userId, out var sessionId))
            return ReportUnauthorizedFromLinkResult.InvalidToken;

        var user = await userManager.FindByIdAsync(userId.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return ReportUnauthorizedFromLinkResult.UserNotFound;

        // Revoke only the specific session that was flagged as suspicious.
        await refreshTokenStore.RevokeBySessionIdAsync(userId, sessionId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            await notificationService.NotifyAsync(
                new NotificationEvent(
                    NotificationKind.SecurityAlert,
                    new List<NotificationRecipient> { new(null, user.Email, null) },
                    new Dictionary<string, string>
                    {
                        ["reason"] = "unauthorized_session_reported",
                        ["occurredAt"] = DateTime.UtcNow.ToString("O"),
                    }),
                cancellationToken);
        }

        return ReportUnauthorizedFromLinkResult.Success;
    }
}
