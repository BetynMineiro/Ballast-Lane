namespace Ballast.Application.Services.Auth;

/// <summary>Email alert after sign-in + signed link for "this wasn't me". Bind from "LoginNotification".</summary>
public sealed class LoginNotificationOptions
{
    public const string SectionName = "LoginNotification";

    /// <summary>When false, no email is sent after login.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Public web app origin (no trailing slash), e.g. http://localhost:4000.</summary>
    public string PublicAppBaseUrl { get; set; } = "http://localhost:4000";

    /// <summary>Path on the SPA that reads ?token= and calls the API.</summary>
    public string ReportPath { get; set; } = "/auth/report-unrecognized-login";

    /// <summary>UTF-8 secret for HMAC; use at least 32 characters for strong keys.</summary>
    public string TokenSigningKey { get; set; } = string.Empty;

    public int TokenLifetimeHours { get; set; } = 720;
}
