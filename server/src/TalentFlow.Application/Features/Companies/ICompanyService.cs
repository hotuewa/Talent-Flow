using TalentFlow.Application.Features.Companies.Dtos;

namespace TalentFlow.Application.Features.Companies;

/// <summary>
/// Zarządzanie firmą (profil, członkowie, zaproszenia). Implementacja w Infrastructure
/// (UserManager + AppDbContext) — akceptacja zaproszenia tworzy membership i nadaje rolę.
/// </summary>
public interface ICompanyService
{
    Task<CompanyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CompanyResponse> GetMyAsync(CancellationToken cancellationToken);
    Task<CompanyResponse> UpdateMyAsync(UpdateCompanyRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<CompanyMemberResponse>> GetMembersAsync(CancellationToken cancellationToken);
    Task<InvitationResponse> InviteAsync(InviteRecruiterRequest request, CancellationToken cancellationToken);
    Task<CompanyResponse> AcceptInvitationAsync(AcceptInvitationRequest request, CancellationToken cancellationToken);
}
