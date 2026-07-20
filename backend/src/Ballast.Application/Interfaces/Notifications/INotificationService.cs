using Ballast.Application.Services.Notifications;

namespace Ballast.Application.Interfaces.Notifications;

/// <summary>Publishes a notification event. The email adapter renders/logs it.</summary>
public interface INotificationService
{
    Task NotifyAsync(NotificationEvent notification, CancellationToken ct = default);
}
