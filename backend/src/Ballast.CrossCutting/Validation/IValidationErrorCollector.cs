namespace Ballast.CrossCutting.Validation;

/// <summary>
/// Service to communicate validation/business rule errors along the flow (use case → controller/job).
/// </summary>
public interface IValidationErrorCollector
{
    void AddError(string message, string? code = null);
    bool HasErrors { get; }
    IReadOnlyList<string> GetErrors();
    /// <summary>The first stable error code recorded, or null when none of the errors carried a code.</summary>
    string? FirstCode { get; }
    void Clear();
}
