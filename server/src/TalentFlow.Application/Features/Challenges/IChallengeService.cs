using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Challenges;

public interface IChallengeService
{
    Task<ChallengeResponse> CreateAsync(CreateChallengeRequest request, CancellationToken cancellationToken);
    Task<ChallengeResponse> UpdateAsync(Guid id, UpdateChallengeRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<ChallengeResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Paginated<ChallengeResponse>> GetPublishedAsync(ChallengeDifficulty? difficulty, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChallengeResponse>> GetMyCompanyChallengesAsync(CancellationToken cancellationToken);
    Task<ChallengeResponse> PublishAsync(Guid id, CancellationToken cancellationToken);
    Task<ChallengeResponse> CloseAsync(Guid id, CancellationToken cancellationToken);
}
