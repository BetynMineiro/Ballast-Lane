namespace Ballast.Application.Services.Notifications;

/// <summary>
/// Slim, product-agnostic notification event. The producer states WHAT happened (<see cref="EventType"/>)
/// and supplies structured <see cref="Params"/>; the email stub renders/logs downstream.
/// </summary>
/// <param name="EventType">Stable event identifier (a <see cref="NotificationKind"/> constant).</param>
/// <param name="Recipients">Who should receive the notification.</param>
/// <param name="Params">Structured fields for template substitution. Never null.</param>
/// <param name="Locale">Optional preferred locale; resolved downstream when null.</param>
public record NotificationEvent(
    string EventType,
    IReadOnlyList<NotificationRecipient> Recipients,
    IReadOnlyDictionary<string, string>? Params = null,
    string? Locale = null)
{
    /// <summary>Structured fields for template substitution. Never null.</summary>
    public IReadOnlyDictionary<string, string> Params { get; init; } = Params ?? EmptyParams;

    private static readonly IReadOnlyDictionary<string, string> EmptyParams = new Dictionary<string, string>(0);
}

/// <summary>A notification recipient. At least one of Email/Phone is expected; UserId is optional context.</summary>
public record NotificationRecipient(Guid? UserId, string? Email, string? Phone);

/// <summary>Stable event identifiers for auth/account notifications.</summary>
public static class NotificationKind
{
    public const string EmailConfirmation = "EmailConfirmation";
    public const string Welcome = "Welcome";
    public const string PasswordResetCode = "PasswordResetCode";
    public const string PasswordChanged = "PasswordChanged";
    public const string LoginAlert = "LoginAlert";
    public const string SecurityAlert = "SecurityAlert";
    public const string AccountSuspended = "AccountSuspended";
    public const string PhoneChanged = "PhoneChanged";
}
