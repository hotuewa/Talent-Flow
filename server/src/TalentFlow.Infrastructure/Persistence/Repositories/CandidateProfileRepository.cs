using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Features.Candidates;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Persistence.Repositories;

public sealed class CandidateProfileRepository : ICandidateProfileRepository
{
    private readonly AppDbContext _db;

    public CandidateProfileRepository(AppDbContext db) => _db = db;

    // Śledzony (używany do Update).
    public Task<CandidateProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        _db.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public void AddProfile(CandidateProfile profile) => _db.CandidateProfiles.Add(profile);

    public async Task<IReadOnlyList<CandidateSkill>> GetSkillsAsync(Guid userId, CancellationToken cancellationToken) =>
        await _db.CandidateSkills
            .AsNoTracking()
            .Include(cs => cs.Skill)
            .Where(cs => cs.CandidateUserId == userId)
            .ToListAsync(cancellationToken);

    public async Task ReplaceSkillsAsync(Guid userId, IReadOnlyList<CandidateSkill> skills, CancellationToken cancellationToken)
    {
        var existing = await _db.CandidateSkills
            .Where(cs => cs.CandidateUserId == userId)
            .ToListAsync(cancellationToken);

        _db.CandidateSkills.RemoveRange(existing);
        _db.CandidateSkills.AddRange(skills);
    }

    public async Task<(IReadOnlyList<CandidateProfile> Items, int TotalCount)> SearchPublicAsync(
        bool? openToWork, Guid? skillId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.CandidateProfiles
            .AsNoTracking()
            .Where(p => p.Visibility == ProfileVisibility.Public);

        if (openToWork.HasValue)
            query = query.Where(p => p.IsOpenToWork == openToWork.Value);

        if (skillId.HasValue)
            query = query.Where(p => _db.CandidateSkills
                .Any(cs => cs.CandidateUserId == p.UserId && cs.SkillId == skillId.Value));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(p => p.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
