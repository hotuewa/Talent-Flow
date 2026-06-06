namespace TalentFlow.Application.Common.Exceptions;

/// <summary>Uwierzytelniony, ale brak uprawnień / limit planu → mapowane na HTTP 403.</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
