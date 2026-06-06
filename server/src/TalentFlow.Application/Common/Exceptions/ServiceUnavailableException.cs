namespace TalentFlow.Application.Common.Exceptions;

/// <summary>Usługa zewnętrzna niedostępna / nieskonfigurowana → mapowane na HTTP 503.</summary>
public class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message) : base(message) { }
}
