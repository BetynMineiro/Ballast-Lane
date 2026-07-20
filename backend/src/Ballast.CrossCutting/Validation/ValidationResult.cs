namespace Ballast.CrossCutting.Validation;

/// <summary>
/// Validation result (Validator pattern).
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; private init; }
    public IReadOnlyList<string> Errors { get; private init; } = [];

    public static ValidationResult Ok() => new() { IsValid = true };
    public static ValidationResult Fail(IEnumerable<string> errors) => new()
    {
        IsValid = false,
        Errors = errors.ToList()
    };
}
