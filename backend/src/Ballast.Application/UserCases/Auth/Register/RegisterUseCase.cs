using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.EntityId;
using Ballast.Application.Services.Notifications;
using Ballast.Application.UserCases.Users.CreateUser;
using Ballast.CrossCutting.Configurations;
using Ballast.CrossCutting.Logging;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Auth.Register;

public class RegisterUseCase(
    UserManager<ApplicationUser> userManager,
    IEntityIdGenerator idGenerator,
    IValidator<RegisterRequest> registerValidator,
    IValidationErrorCollector errorCollector,
    IEmailConfirmationTokenStore confirmationTokenStore,
    INotificationService notificationService,
    IOptions<JwtOptions> jwtOptions,
    IAuthMetrics authMetrics,
    IDefaultRoleNameProvider defaultRoleNameProvider,
    IHostEnvironment hostEnvironment,
    ILogger<RegisterUseCase> logger) : IRegisterUseCase
{
    public async Task<RegisterResponse?> ExecuteAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var validation = registerValidator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Register, false);
            return null;
        }

        var existing = await userManager.FindByEmailAsync(request.Email).WaitAsync(cancellationToken);
        if (existing != null)
        {
            // No user enumeration: deleted / already-confirmed accounts get the same success-shaped response.
            if (existing.DeletedAtUtc != null || existing.EmailConfirmed)
            {
                logger.LogInformation(
                    "[Register] Email {MaskedEmail} resolves to an existing account {UserId}; returning generic success.",
                    existing.Email.MaskEmail(), existing.Id);
                authMetrics.RecordAuthOperation(AuthMetricsOperations.Register, true);
                return new RegisterResponse(existing.Id, request.Email);
            }

            // Account exists but email not confirmed — update password + resend confirmation.
            logger.LogWarning("[Register] Email {MaskedEmail} already registered but not confirmed — updating password and resending confirmation code.", existing.Email.MaskEmail());
            var removeResult = await userManager.RemovePasswordAsync(existing).WaitAsync(cancellationToken);
            if (removeResult.Succeeded)
                await userManager.AddPasswordAsync(existing, request.Password).WaitAsync(cancellationToken);
            await EnsureDefaultRoleAsync(existing, cancellationToken);
            await confirmationTokenStore.InvalidateAllForUserAsync(existing.Id, cancellationToken);
            var newCode = ConfirmationCodeGenerator.Generate();
            var newExpiresAt = DateTime.UtcNow.AddMinutes(jwtOptions.Value.EmailConfirmationExpirationMinutes);
            await confirmationTokenStore.SaveAsync(existing.Id, newCode, newExpiresAt, cancellationToken);
            await NotifyEmailConfirmationAsync(existing.Email!, newCode, cancellationToken);
            logger.LogDev(hostEnvironment, "Resent confirmation code for {Email}: {Code}", existing.Email, newCode);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Register, true);
            return new RegisterResponse(existing.Id, existing.Email ?? string.Empty,
                "Confirmation email resent. Please check your email to confirm your account.");
        }

        var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        var userName = string.IsNullOrWhiteSpace(request.UserName) ? request.Email : request.UserName.Trim();
        var user = new ApplicationUser
        {
            Id = idGenerator.NewId(),
            UserName = userName,
            Email = request.Email,
            EmailConfirmed = false,
            PhoneNumber = phone,
            PhoneNumberConfirmed = false,
            CreatedAtUtc = DateTime.UtcNow
        };
        var result = await userManager.CreateAsync(user, request.Password).WaitAsync(cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors)
                errorCollector.AddError(err.Description);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Register, false);
            return null;
        }

        await EnsureDefaultRoleAsync(user, cancellationToken);

        var code = ConfirmationCodeGenerator.Generate();
        var expiresAt = DateTime.UtcNow.AddMinutes(jwtOptions.Value.EmailConfirmationExpirationMinutes);
        await confirmationTokenStore.SaveAsync(user.Id, code, expiresAt, cancellationToken);
        await NotifyEmailConfirmationAsync(user.Email!, code, cancellationToken);
        logger.LogDev(hostEnvironment, "Confirmation code for {Email}: {Code}", user.Email, code);

        authMetrics.RecordAuthOperation(AuthMetricsOperations.Register, true);
        return new RegisterResponse(user.Id, user.Email ?? string.Empty);
    }

    private Task NotifyEmailConfirmationAsync(string email, string code, CancellationToken cancellationToken) =>
        notificationService.NotifyAsync(
            new NotificationEvent(
                NotificationKind.EmailConfirmation,
                new List<NotificationRecipient> { new(null, email, null) },
                new Dictionary<string, string> { ["code"] = code }),
            cancellationToken);

    /// <summary>Assigns the default (Client) role. Signup must never assign Admin.</summary>
    private async Task EnsureDefaultRoleAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var currentRoles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken);
        if (currentRoles.Any(r => !string.Equals(r, RoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
            return;

        var roleName = await defaultRoleNameProvider.GetDefaultRoleNameAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(roleName) || string.Equals(roleName, RoleNames.Admin, StringComparison.OrdinalIgnoreCase))
            return;
        await userManager.AddToRoleAsync(user, roleName).WaitAsync(cancellationToken);
    }
}
