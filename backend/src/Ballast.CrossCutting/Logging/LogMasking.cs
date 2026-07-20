namespace Ballast.CrossCutting.Logging;

/// <summary>
/// LGPD-aware masking helpers for log lines that need to identify "which user" without leaking the raw identifier.
/// </summary>
public static class LogMasking
{
    /// <summary>Returns <c>x***@domain.tld</c>. Returns the input unchanged when empty/null or not shaped like an email.</summary>
    public static string MaskEmail(this string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return string.Empty;
        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex == email.Length - 1) return email;
        var localPart = email[..atIndex];
        var domain = email[atIndex..];
        return localPart.Length == 1
            ? $"{localPart}***{domain}"
            : $"{localPart[0]}***{domain}";
    }

}
