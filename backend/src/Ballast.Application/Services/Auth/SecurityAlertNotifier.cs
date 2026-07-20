using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Notifications;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.Services.Auth;

/// <summary>
/// Turns a security event (sessions revoked due to suspicious activity) into a user-facing alert.
/// Publishes best-effort — a failure here must never break the protective action that triggered it.
/// </summary>
public sealed class SecurityAlertNotifier(
    UserManager<ApplicationUser> userManager,
    INotificationService notificationService,
    ILogger<SecurityAlertNotifier> logger) : ISecurityAlertNotifier
{
    public async Task NotifySessionsRevokedAsync(Guid userId, string reason, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await userManager.FindByIdAsync(userId.ToString()).WaitAsync(cancellationToken).ConfigureAwait(false);
            if (user is null || user.DeletedAtUtc is not null || string.IsNullOrWhiteSpace(user.Email))
                return;

            await notificationService.NotifyAsync(
                new NotificationEvent(
                    NotificationKind.SecurityAlert,
                    new List<NotificationRecipient> { new(null, user.Email, null) },
                    new Dictionary<string, string>
                    {
                        ["reason"] = reason,
                        ["occurredAt"] = DateTime.UtcNow.ToString("O"),
                    }),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send security alert ({Reason}) for user {UserId}.", reason, userId);
        }
    }
}
