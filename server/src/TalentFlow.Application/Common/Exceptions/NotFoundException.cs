namespace TalentFlow.Application.Common.Exceptions;

/// <summary>Zasób nie istnieje → mapowane na HTTP 404.</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
