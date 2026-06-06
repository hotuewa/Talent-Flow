using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Repositories;

public sealed class SkillRepository : ISkillRepository
{
    private const int MaxResults = 50;

    private readonly AppDbContext _db;

    public SkillRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Skill>> SearchAsync(string? search, CancellationToken cancellationToken)
    {
        var query = _db.Skills.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.Contains(search)); // LIKE %search% (kolacja CI)

        return await query
            .OrderBy(s => s.Name)
            .Take(MaxResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Skill>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken) =>
        await _db.Skills.AsNoTracking().Where(s => ids.Contains(s.Id)).ToListAsync(cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken) =>
        _db.Skills.AnyAsync(s => s.Name == name, cancellationToken);

    public Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken) =>
        _db.Skills.AnyAsync(s => s.Slug == slug, cancellationToken);

    public void Add(Skill skill) => _db.Skills.Add(skill);
}
