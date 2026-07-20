using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Configurations;
using Ballast.CrossCutting.Logging;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Users.AdminSendPasswordReset;

/// <summary>Admin-initiated password reset: sends a one-time code to a user's email. Caller must be an admin (API layer).</summary>
public interface IAdminSendPasswordResetUseCase
{
    Task<bool> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class AdminSendPasswordResetUseCase(
    UserManager<ApplicationUser> userManager,
    IPasswordResetCodeStore codeStore,
    INotificationService notificationService,
    IOptions<JwtOptions> jwtOptions,
    IValidationErrorCollector errorCollector,
    IHostEnvironment hostEnvironment,
    ILogger<AdminSendPasswordResetUseCase> logger) : IAdminSendPasswordResetUseCase
{
    public async Task<bool> ExecuteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return true; // no user enumeration

        if (!user.EmailConfirmed)
        {
            errorCollector.AddError("The user's email address has not been confirmed yet.");
            return false;
        }

        await codeStore.InvalidateAllForUserAsync(user.Id, cancellationToken);

        var code = ConfirmationCodeGenerator.Generate();
        var expiresAt = DateTime.UtcNow.AddMinutes(jwtOptions.Value.PasswordResetCodeExpirationMinutes);
        await codeStore.SaveAsync(user.Id, code, expiresAt, cancellationToken);

        await notificationService.NotifyAsync(
            new NotificationEvent(
                NotificationKind.PasswordResetCode,
                new List<NotificationRecipient> { new(null, user.Email!, null) },
                new Dictionary<string, string> { ["code"] = code }),
            cancellationToken);

        logger.LogDev(hostEnvironment, "Admin-initiated password reset for {Email}: {Code}", user.Email, code);

        return true;
    }
}
