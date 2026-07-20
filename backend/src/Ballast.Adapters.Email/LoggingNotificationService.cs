using Microsoft.Extensions.Logging;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Notifications;

namespace Ballast.Adapters.Email;

/// <summary>
/// The only email implementation: a local stub that logs the auth code/token instead of sending an email.
/// Reads <see cref="NotificationEvent.EventType"/> and <c>Params["code"]</c> / <c>Params["link"]</c>.
/// </summary>
public sealed class LoggingNotificationService(ILogger<LoggingNotificationService> logger) : INotificationService
{
    public Task NotifyAsync(NotificationEvent notification, CancellationToken ct = default)
    {
        var kind = notification.EventType;
        var recipientEmail = notification.Recipients.FirstOrDefault(r => !string.IsNullOrWhiteSpace(r.Email))?.Email ?? "(none)";
        var code = notification.Params.TryGetValue("code", out var c) ? c : "(none)";
        var link = notification.Params.TryGetValue("link", out var l) ? l
            : notification.Params.TryGetValue("reportLink", out var rl) ? rl
            : "(none)";

        logger.LogInformation(
            "\n\n\n\n\n" +
            "==================== BALLAST AUTH EMAIL (STUB — NOT SENT) ====================\n" +
            "Kind : {Kind}\nTo   : {To}\nCode/Token : {Code}\nLink : {Link}\n" +
            "This is a local stub; wire a real email provider before production.\n" +
            "=============================================================================" +
            "\n\n\n\n\n",
            kind, recipientEmail, code, link);

        return Task.CompletedTask;
    }
}
