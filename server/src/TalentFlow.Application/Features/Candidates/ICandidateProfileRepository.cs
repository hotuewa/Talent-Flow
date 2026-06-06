using TalentFlow.Domain.Entities;

namespace TalentFlow.Application.Features.Candidates;

public interface ICandidateProfileRepository
{
    Task<CandidateProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    void AddProfile(CandidateProfile profile);
    Task<IReadOnlyList<CandidateSkill>> GetSkillsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Zastępuje cały zestaw umiejętności kandydata (usuwa stare, dodaje nowe). Bez zapisu — commit przez UnitOfWork.</summary>
    Task ReplaceSkillsAsync(Guid userId, IReadOnlyList<CandidateSkill> skills, CancellationToken cancellationToken);

    Task<(IReadOnlyList<CandidateProfile> Items, int TotalCount)> SearchPublicAsync(
        bool? openToWork, Guid? skillId, int page, int pageSize, CancellationToken cancellationToken);
}
