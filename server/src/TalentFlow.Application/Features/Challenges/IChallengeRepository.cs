using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Challenges;

public interface IChallengeRepository
{
    void Add(Challenge challenge);
    void Remove(Challenge challenge);
    Task<Challenge?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Challenge> Items, int TotalCount)> GetPublishedAsync(
        ChallengeDifficulty? difficulty, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<Challenge>> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken);
    Task<int> CountPublishedByCompanyAsync(Guid companyId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChallengeSkill>> GetSkillsForChallengeAsync(Guid challengeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ChallengeSkill>> GetSkillsForChallengesAsync(IEnumerable<Guid> challengeIds, CancellationToken cancellationToken);
    Task ReplaceSkillsAsync(Guid challengeId, IReadOnlyList<ChallengeSkill> skills, CancellationToken cancellationToken);
}
