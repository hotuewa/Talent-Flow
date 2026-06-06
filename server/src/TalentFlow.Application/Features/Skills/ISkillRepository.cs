using TalentFlow.Domain.Entities;

namespace TalentFlow.Application.Features.Skills;

/// <summary>Dostęp do danych umiejętności. Implementacja w Infrastructure (EF Core).</summary>
public interface ISkillRepository
{
    Task<IReadOnlyList<Skill>> SearchAsync(string? search, CancellationToken cancellationToken);
    Task<IReadOnlyList<Skill>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken);
    Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken);
    void Add(Skill skill);
}
