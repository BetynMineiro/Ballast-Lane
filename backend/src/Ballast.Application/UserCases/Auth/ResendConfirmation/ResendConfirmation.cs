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

namespace Ballast.Application.UserCases.Auth.ResendConfirmation;

public record ResendConfirmationRequest
{
    public string Email { get; init; } = string.Empty;
}

public interface IResendConfirmationUseCase
{
    Task<bool> ExecuteAsync(ResendConfirmationRequest request, CancellationToken cancellationToken = default);
}

public class ResendConfirmationUseCase(
    UserManager<ApplicationUser> userManager,
    IEmailConfirmationTokenStore confirmationTokenStore,
    INotificationService notificationService,
    IOptions<JwtOptions> jwtOptions,
    IValidationErrorCollector errorCollector,
    IHostEnvironment hostEnvironment,
    ILogger<ResendConfirmationUseCase> logger) : IResendConfirmationUseCase
{
    public async Task<bool> ExecuteAsync(ResendConfirmationRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            errorCollector.AddError("Email is required.");
            return false;
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim()).WaitAsync(cancellationToken);

        // Silently succeed for unknown / already-confirmed accounts (no user enumeration).
        if (user == null || user.DeletedAtUtc != null)
            return true;

        if (user.EmailConfirmed)
        {
            logger.LogInformation("[ResendConfirmation] Email {MaskedEmail} already confirmed for user {UserId}; no email sent.", user.Email.MaskEmail(), user.Id);
            return true;
        }

        await confirmationTokenStore.InvalidateAllForUserAsync(user.Id, cancellationToken);

        var code = ConfirmationCodeGenerator.Generate();
        var expiresAt = DateTime.UtcNow.AddMinutes(jwtOptions.Value.EmailConfirmationExpirationMinutes);
        await confirmationTokenStore.SaveAsync(user.Id, code, expiresAt, cancellationToken);
        await notificationService.NotifyAsync(
            new NotificationEvent(
                NotificationKind.EmailConfirmation,
                new List<NotificationRecipient> { new(null, user.Email!, null) },
                new Dictionary<string, string> { ["code"] = code }),
            cancellationToken);

        logger.LogDev(hostEnvironment, "Resend confirmation code for {Email}: {Code}", user.Email, code);

        return true;
    }
}
