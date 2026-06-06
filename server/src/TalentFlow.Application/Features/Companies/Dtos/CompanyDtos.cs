using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Companies.Dtos;

public record CompanyResponse(Guid Id, string Name, string Slug, string? Description, string? WebsiteUrl);

public record UpdateCompanyRequest(string? Description, string? WebsiteUrl);

public record CompanyMemberResponse(
    Guid UserId, string Email, string FirstName, string LastName, string Role, DateTime JoinedAt);

public record InviteRecruiterRequest(string Email, CompanyRole Role);

public record InvitationResponse(Guid Id, string Email, string Role, DateTime ExpiresAt);

public record AcceptInvitationRequest(string Token);
