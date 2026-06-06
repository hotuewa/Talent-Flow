using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Submissions;

public interface ISubmissionRepository
{
    void Add(Submission submission);
    Task<Submission?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid challengeId, Guid candidateUserId, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Submission> Items, int TotalCount)> GetByChallengeAsync(
        Guid challengeId, SubmissionStatus? status, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<Submission>> GetByCandidateAsync(Guid candidateUserId, CancellationToken cancellationToken);
}
