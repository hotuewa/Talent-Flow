using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Persistence.Repositories;

public sealed class ChallengeRepository : IChallengeRepository
{
    private readonly AppDbContext _db;

    public ChallengeRepository(AppDbContext db) => _db = db;

    public void Add(Challenge challenge) => _db.Challenges.Add(challenge);

    public void Remove(Challenge challenge) => _db.Challenges.Remove(challenge);

    // Śledzony (używany też przez publish/close do mutacji).
    public Task<Challenge?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Challenges.Include(c => c.Company).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Challenge> Items, int TotalCount)> GetPublishedAsync(
        ChallengeDifficulty? difficulty, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.Challenges
            .AsNoTracking()
            .Include(c => c.Company)
            .Where(c => c.Status == ChallengeStatus.Published);

        if (difficulty.HasValue)
            query = query.Where(c => c.Difficulty == difficulty.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.PublishedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<IReadOnlyList<Challenge>> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        await _db.Challenges
            .AsNoTracking()
            .Include(c => c.Company)
            .Where(c => c.CompanyId == companyId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<int> CountPublishedByCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        _db.Challenges.CountAsync(
            c => c.CompanyId == companyId && c.Status == ChallengeStatus.Published, cancellationToken);

    public async Task<IReadOnlyList<ChallengeSkill>> GetSkillsForChallengeAsync(Guid challengeId, CancellationToken cancellationToken) =>
        await _db.ChallengeSkills.AsNoTracking().Include(cs => cs.Skill)
            .Where(cs => cs.ChallengeId == challengeId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ChallengeSkill>> GetSkillsForChallengesAsync(IEnumerable<Guid> challengeIds, CancellationToken cancellationToken) =>
        await _db.ChallengeSkills.AsNoTracking().Include(cs => cs.Skill)
            .Where(cs => challengeIds.Contains(cs.ChallengeId)).ToListAsync(cancellationToken);

    public async Task ReplaceSkillsAsync(Guid challengeId, IReadOnlyList<ChallengeSkill> skills, CancellationToken cancellationToken)
    {
        var existing = await _db.ChallengeSkills.Where(cs => cs.ChallengeId == challengeId).ToListAsync(cancellationToken);
        _db.ChallengeSkills.RemoveRange(existing);
        _db.ChallengeSkills.AddRange(skills);
    }
}
