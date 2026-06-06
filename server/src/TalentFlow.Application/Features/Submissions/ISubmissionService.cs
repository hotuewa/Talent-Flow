using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Submissions.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Submissions;

public interface ISubmissionService
{
    Task<SubmissionResponse> SubmitAsync(Guid challengeId, CreateSubmissionRequest request, CancellationToken cancellationToken);
    Task<Paginated<SubmissionResponse>> GetForChallengeAsync(Guid challengeId, SubmissionStatus? status, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<SubmissionResponse>> GetMyAsync(CancellationToken cancellationToken);
    Task<SubmissionResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
