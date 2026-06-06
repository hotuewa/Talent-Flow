using TalentFlow.Domain.Entities;

namespace TalentFlow.Application.Features.Reviews;

public interface IReviewRepository
{
    void Add(SubmissionReview review);
    Task<IReadOnlyList<SubmissionReview>> GetBySubmissionAsync(Guid submissionId, CancellationToken cancellationToken);
}
