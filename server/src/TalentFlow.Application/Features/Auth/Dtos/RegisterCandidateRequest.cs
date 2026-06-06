namespace TalentFlow.Application.Features.Auth.Dtos;

public record RegisterCandidateRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    IReadOnlyList<ConsentInput> Consents) : IRegistrationRequest;
