namespace TalentFlow.Application.Common.Exceptions;

/// <summary>Błędy walidacji (pole → komunikaty) → mapowane na HTTP 400 ValidationProblemDetails.</summary>
public class ValidationException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("Wystąpiły błędy walidacji.")
        => Errors = errors;

    public ValidationException(string field, string error)
        : this(new Dictionary<string, string[]> { [field] = new[] { error } })
    {
    }
}
