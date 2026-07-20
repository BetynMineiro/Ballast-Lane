using Microsoft.AspNetCore.Http;

namespace Ballast.CrossCutting.Web;

/// <summary>
/// Issues and reads the refresh-token HttpOnly cookie for browser clients. The web client sends
/// <c>X-Client-Platform: web</c> so the controller sets the cookie; mobile/API clients omit it and
/// keep using the JSON body's RefreshToken — both flows work side by side.
/// </summary>
public static class RefreshTokenCookie
{
    private const string CookieName = "ballast_refresh";

    /// <summary>Cookie path: every refresh + revoke endpoint lives under this prefix.</summary>
    private const string CookiePath = "/v1/ballast/auth";

    public const string WebPlatformHeader = "web";

    public static bool IsWebClient(HttpRequest request) =>
        string.Equals(
            request.Headers["X-Client-Platform"].ToString(),
            WebPlatformHeader,
            StringComparison.OrdinalIgnoreCase);

    public static void Set(HttpResponse response, string refreshToken, DateTime expiresUtc) =>
        response.Cookies.Append(CookieName, refreshToken, BuildOptions(expiresUtc));

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Append(CookieName, string.Empty, BuildOptions(DateTime.UtcNow.AddDays(-1)));
        response.Cookies.Delete(CookieName, new CookieOptions { Path = CookiePath });
    }

    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(CookieName, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;

    private static CookieOptions BuildOptions(DateTime expiresUtc) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = CookiePath,
        Expires = expiresUtc,
        IsEssential = true,
    };
}
