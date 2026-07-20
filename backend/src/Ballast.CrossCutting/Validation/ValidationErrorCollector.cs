namespace Ballast.CrossCutting.Validation;

/// <summary>
/// In-memory implementation, scoped per request.
/// </summary>
public class ValidationErrorCollector : IValidationErrorCollector
{
    private readonly List<string> _errors = [];

    public string? FirstCode { get; private set; }

    public bool HasErrors => _errors.Count > 0;

    public void AddError(string message, string? code = null)
    {
        _errors.Add(message);
        if (FirstCode == null && !string.IsNullOrWhiteSpace(code))
            FirstCode = code;
    }
    public IReadOnlyList<string> GetErrors() => _errors.AsReadOnly();
    public void Clear()
    {
        _errors.Clear();
        FirstCode = null;
    }
}