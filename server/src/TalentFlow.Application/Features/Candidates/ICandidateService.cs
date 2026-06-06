using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Candidates.Dtos;

namespace TalentFlow.Application.Features.Candidates;

public interface ICandidateService
{
    Task<CandidateProfileResponse> GetMyProfileAsync(CancellationToken cancellationToken);
    Task<CandidateProfileResponse> UpdateMyProfileAsync(UpdateCandidateProfileRequest request, CancellationToken cancellationToken);
    Task SetMySkillsAsync(SetCandidateSkillsRequest request, CancellationToken cancellationToken);
    Task<CandidateProfileResponse> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<Paginated<CandidateListItemResponse>> SearchAsync(bool? openToWork, Guid? skillId, int page, int pageSize, CancellationToken cancellationToken);
}
