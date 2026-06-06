namespace TalentFlow.Application.Common.Exceptions;

/// <summary>Nieudane uwierzytelnienie → mapowane na HTTP 401.</summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}
