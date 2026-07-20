using Microsoft.AspNetCore.Identity;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Auth.ConfirmEmail;

/// <summary>Request to confirm email using the code received by email (same flow as password reset).</summary>
public record ConfirmEmailRequest
{
    public string Email { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
}

/// <summary>Confirms the user's email using the one-time code. Sets EmailConfirmed = true and consumes the token.</summary>
public interface IConfirmEmailUseCase
{
    Task<bool> ExecuteAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);
}

public class ConfirmEmailUseCase(
    IEmailConfirmationTokenStore tokenStore,
    UserManager<ApplicationUser> userManager,
    IValidator<ConfirmEmailRequest> validator,
    IValidationErrorCollector errorCollector,
    IAuthMetrics authMetrics,
    INotificationService notificationService) : IConfirmEmailUseCase
{
    public async Task<bool> ExecuteAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ConfirmEmail, false);
            return false;
        }

        // Unify error responses so the caller cannot distinguish "user not found" from "invalid code".
        const string genericInvalidMessage = "Invalid or expired confirmation code. Please request a new confirmation email.";
        var email = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(email).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
        {
            errorCollector.AddError(genericInvalidMessage);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ConfirmEmail, false);
            return false;
        }

        var valid = await tokenStore.ValidateAndConsumeAsync(user.Id, request.Code.Trim(), cancellationToken);
        if (!valid)
        {
            errorCollector.AddError(genericInvalidMessage);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ConfirmEmail, false);
            return false;
        }

        if (user.EmailConfirmed)
        {
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ConfirmEmail, true);
            return true; // Idempotent: already confirmed — do NOT re-send welcome email.
        }

        user.EmailConfirmed = true;
        var result = await userManager.UpdateAsync(user).WaitAsync(cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors)
                errorCollector.AddError(err.Description);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.ConfirmEmail, false);
            return false;
        }

        await notificationService.NotifyAsync(
            new NotificationEvent(
                NotificationKind.Welcome,
                new List<NotificationRecipient> { new(null, user.Email!, null) },
                new Dictionary<string, string> { ["userName"] = user.UserName ?? string.Empty }),
            cancellationToken).ConfigureAwait(false);

        authMetrics.RecordAuthOperation(AuthMetricsOperations.ConfirmEmail, true);
        return true;
    }
}
