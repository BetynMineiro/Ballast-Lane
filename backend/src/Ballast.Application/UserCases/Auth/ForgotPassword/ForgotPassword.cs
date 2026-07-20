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

namespace Ballast.Application.UserCases.Auth.ForgotPassword;

/// <summary>Request to send a password reset code to the user's email.</summary>
public record ForgotPasswordRequest
{
    public string Email { get; init; } = string.Empty;
}

/// <summary>Sends a one-time code to the user's email for password reset. Always returns success (no user enumeration).</summary>
public interface IForgotPasswordUseCase
{
    Task<bool> ExecuteAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
}

public class ForgotPasswordUseCase(
    IPasswordResetCodeStore codeStore,
    INotificationService notificationService,
    IValidator<ForgotPasswordRequest> validator,
    IValidationErrorCollector errorCollector,
    IOptions<JwtOptions> jwtOptions,
    UserManager<ApplicationUser> userManager,
    IAuthMetrics authMetrics,
    IHostEnvironment hostEnvironment,
    ILogger<ForgotPasswordUseCase> logger) : IForgotPasswordUseCase
{
    public async Task<bool> ExecuteAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ForgotPassword, false);
            return false;
        }

        var email = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(email).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
            return true; // Don't reveal that the email doesn't exist.

        if (!user.EmailConfirmed)
        {
            logger.LogInformation("[ForgotPassword] Unconfirmed user {UserId} requested a reset; no email sent.", user.Id);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ForgotPassword, true);
            return true;
        }

        await codeStore.InvalidateAllForUserAsync(user.Id, cancellationToken);

        var code = ConfirmationCodeGenerator.Generate();
        var expiresAt = DateTime.UtcNow.AddMinutes(jwtOptions.Value.PasswordResetCodeExpirationMinutes);
        await codeStore.SaveAsync(user.Id, code, expiresAt, cancellationToken);

        await notificationService.NotifyAsync(
            new NotificationEvent(
                NotificationKind.PasswordResetCode,
                new List<NotificationRecipient> { new(null, email, null) },
                new Dictionary<string, string> { ["code"] = code }),
            cancellationToken);

        logger.LogDev(hostEnvironment, "Password reset code for {Email}: {Code} — Use this on the reset-password page.", email, code);

        authMetrics.RecordAuthOperation(AuthMetricsOperations.ForgotPassword, true);
        return true;
    }
}
