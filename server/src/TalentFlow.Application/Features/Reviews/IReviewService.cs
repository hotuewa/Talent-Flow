using TalentFlow.Application.Features.Reviews.Dtos;

namespace TalentFlow.Application.Features.Reviews;

public interface IReviewService
{
    Task<ReviewResponse> CreateAsync(Guid submissionId, CreateReviewRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReviewResponse>> GetForSubmissionAsync(Guid submissionId, CancellationToken cancellationToken);
}
