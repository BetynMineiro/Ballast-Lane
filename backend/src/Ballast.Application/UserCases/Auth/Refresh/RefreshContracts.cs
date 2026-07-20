using Ballast.Application.UserCases.Auth.Login;

namespace Ballast.Application.UserCases.Auth.Refresh;

/// <summary>Request to exchange a refresh token for new access (and refresh) tokens. Optional device info.</summary>
public record RefreshTokenRequest
{
    public string RefreshToken { get; init; } = string.Empty;
    public string? DeviceId { get; init; }
    public string? DeviceName { get; init; }
}

public interface IRefreshTokenUseCase
{
    Task<LoginResponse?> ExecuteAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
}
