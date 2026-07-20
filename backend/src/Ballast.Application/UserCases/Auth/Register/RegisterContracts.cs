namespace Ballast.Application.UserCases.Auth.Register;

/// <summary>Request for public user self-registration. The backend always assigns the default (Client) role.</summary>
public record RegisterRequest
{
    public string Email { get; init; } = string.Empty;
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
}

/// <summary>Response after successful registration.</summary>
public record RegisterResponse(
    Guid UserId,
    string Email,
    string Message = "User created. Please check your email to confirm your account.");

public interface IRegisterUseCase
{
    Task<RegisterResponse?> ExecuteAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}
