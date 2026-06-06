namespace TalentFlow.Application.Common;

/// <summary>Abstrakcja czasu — testowalność (wiek, wygasanie tokenów).</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
