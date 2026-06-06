namespace TalentFlow.Application.Common.Exceptions;

/// <summary>Naruszenie reguły unikalności / konflikt stanu → mapowane na HTTP 409.</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
