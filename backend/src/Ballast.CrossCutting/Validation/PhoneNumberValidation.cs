using System.Text.RegularExpressions;

namespace Ballast.CrossCutting.Validation;

/// <summary>
/// Validates phone numbers before insert/update. Accepts optional + and digits (E.164-style); 10–15 digits.
/// </summary>
public static partial class PhoneNumberValidation
{
    [GeneratedRegex(@"^\+?[0-9]{10,15}$", RegexOptions.Compiled)]
    private static partial Regex E164LikeRegex();

    /// <summary>True if null/empty (optional field) or a valid phone format.</summary>
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;
        return E164LikeRegex().IsMatch(value.Trim());
    }

    /// <summary>Returns an error message if invalid, or null if valid/empty.</summary>
    public static string? GetErrorMessage(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (E164LikeRegex().IsMatch(value.Trim()))
            return null;
        return "Phone number must have 10 to 15 digits, optionally prefixed with + (e.g. +351912345678).";
    }
}
