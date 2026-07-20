using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ballast.Application.Interfaces.Notifications;
using Ballast.Application.Services.Jwt.Interfaces;
using Ballast.Application.Services.Notifications;
using Ballast.CrossCutting.Logging;

namespace Ballast.Application.Services.Auth;

/// <summary>Sends a "new sign-in" email with a device summary and signed report link.</summary>
public interface ILoginAlertNotificationService
{
    /// <summary>Fire-and-forget safe: failures are logged; does not throw for email queue issues.</summary>
    Task NotifyNewLoginAsync(
        string? email,
        Guid userId,
        Guid sessionId,
        string? deviceName,
        string? deviceId,
        CancellationToken cancellationToken = default);
}

public sealed class LoginAlertNotificationService(
    IOptions<LoginNotificationOptions> options,
    ILoginReportLinkTokenService tokenService,
    INotificationService notificationService,
    IRefreshTokenStore refreshTokenStore,
    IHostEnvironment hostEnvironment,
    ILogger<LoginAlertNotificationService> logger) : ILoginAlertNotificationService
{
    private const char UrlPathSeparator = '/';

    public async Task NotifyNewLoginAsync(
        string? email,
        Guid userId,
        Guid sessionId,
        string? deviceName,
        string? deviceId,
        CancellationToken cancellationToken = default)
    {
        var o = options.Value;
        if (!o.Enabled || string.IsNullOrWhiteSpace(email))
            return;

        // Only alert on an unrecognized device.
        if (await refreshTokenStore.HasOtherDeviceSessionAsync(userId, deviceId, sessionId, cancellationToken).ConfigureAwait(false))
            return;

        if (!tokenService.IsConfigured)
        {
            logger.LogWarning("Login notification skipped: LoginNotification:TokenSigningKey is missing or shorter than 32 UTF-8 bytes.");
            return;
        }

        string token;
        try
        {
            token = tokenService.CreateToken(userId, sessionId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Login notification: failed to create signed token.");
            return;
        }

        var baseUrl = o.PublicAppBaseUrl.TrimEnd(UrlPathSeparator);
        var path = o.ReportPath.StartsWith(UrlPathSeparator)
            ? o.ReportPath
            : string.Concat(UrlPathSeparator, o.ReportPath);
        var reportLink = $"{baseUrl}{path}?token={Uri.EscapeDataString(token)}";

        logger.LogDev(hostEnvironment,
            "Login notification token (for tests): To={Email} Token={Token} ReportLink={Link}",
            email.Trim(), token, reportLink);

        var deviceSummary = BuildDeviceSummary(deviceName, deviceId);
        var loginAtUtc = DateTime.UtcNow.ToString("O");

        await notificationService.NotifyAsync(
            new NotificationEvent(
                NotificationKind.LoginAlert,
                new List<NotificationRecipient> { new(null, email.Trim(), null) },
                new Dictionary<string, string>
                {
                    ["deviceSummary"] = deviceSummary,
                    ["loginTime"] = loginAtUtc,
                    ["reportLink"] = reportLink,
                }),
            cancellationToken).ConfigureAwait(false);
    }

    private static string BuildDeviceSummary(string? deviceName, string? deviceId)
    {
        var name = string.IsNullOrWhiteSpace(deviceName) ? null : deviceName.Trim();
        var id = string.IsNullOrWhiteSpace(deviceId) ? null : deviceId.Trim();
        if (name != null && id != null)
            return $"{name} ({id})";
        return name ?? id ?? "Unknown device";
    }
}
