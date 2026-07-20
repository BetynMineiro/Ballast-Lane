using Microsoft.AspNetCore.Identity;
using Ballast.Application.Interfaces.Auth;
using Ballast.Application.Services.Auth;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.UserCases.Auth.Login;
using Ballast.CrossCutting.Errors;
using Ballast.CrossCutting.Validation;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.UserCases.Auth.Refresh;

public class RefreshTokenUseCase(
    IRefreshTokenStore refreshTokenStore,
    UserManager<ApplicationUser> userManager,
    IJwtTokenService jwtTokenService,
    IValidator<RefreshTokenRequest> validator,
    IValidationErrorCollector errorCollector,
    ILoginResponseBuilder loginResponseBuilder,
    IAuthMetrics authMetrics) : IRefreshTokenUseCase
{
    public async Task<LoginResponse?> ExecuteAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                errorCollector.AddError(error);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Refresh, false);
            return null;
        }

        var consumed = await refreshTokenStore.ConsumeAsync(request.RefreshToken.Trim(), cancellationToken);
        if (consumed == null)
        {
            errorCollector.AddError("Invalid or expired refresh token.", ErrorCodes.RefreshTokenInvalid);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Refresh, false);
            return null;
        }

        var user = await userManager.FindByIdAsync(consumed.UserId.ToString()).WaitAsync(cancellationToken);
        if (user == null || user.DeletedAtUtc != null)
        {
            errorCollector.AddError("User not found.", ErrorCodes.UserNotFound);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Refresh, false);
            return null;
        }
        if (user.AdminSuspendedAtUtc != null)
        {
            errorCollector.AddError("Account suspended by administrator.", ErrorCodes.AccountSuspended);
            authMetrics.RecordAuthOperation(AuthMetricsOperations.Refresh, false);
            return null;
        }

        var roles = await userManager.GetRolesAsync(user).WaitAsync(cancellationToken).ConfigureAwait(false);
        var tokenResult = jwtTokenService.GenerateToken(user, roles, consumed.RememberMe);
        authMetrics.RecordAuthOperation(AuthMetricsOperations.Refresh, true);
        return await loginResponseBuilder.BuildAndPersistAsync(
            user,
            tokenResult,
            request.DeviceId,
            request.DeviceName,
            consumed.RememberMe,
            // Chain the new token to the just-consumed one so reuse detection can walk the family.
            parentTokenId: consumed.ConsumedTokenId,
            cancellationToken: cancellationToken);
    }
}
