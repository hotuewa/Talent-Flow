namespace TalentFlow.Application.Features.Auth.Dtos;

/// <summary>Wspólne pola obu ścieżek rejestracji — dla współdzielonego walidatora i serwisu.</summary>
public interface IRegistrationRequest
{
    string Email { get; }
    string Password { get; }
    string FirstName { get; }
    string LastName { get; }
    DateOnly DateOfBirth { get; }
    IReadOnlyList<ConsentInput> Consents { get; }
}
