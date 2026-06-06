namespace TalentFlow.Application.Features.Auth.Dtos;

public record RegisterCompanyRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    IReadOnlyList<ConsentInput> Consents,
    string CompanyName) : IRegistrationRequest;
