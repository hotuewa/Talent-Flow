using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Skills.Dtos;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Application.Features.Skills;

public sealed class SkillService : ISkillService
{
    private readonly ISkillRepository _skills;
    private readonly IUnitOfWork _unitOfWork;

    public SkillService(ISkillRepository skills, IUnitOfWork unitOfWork)
    {
        _skills = skills;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<SkillResponse>> SearchAsync(string? search, CancellationToken cancellationToken)
    {
        var skills = await _skills.SearchAsync(search, cancellationToken);
        return skills.Select(MapToResponse).ToList();
    }

    public async Task<SkillResponse> CreateAsync(CreateSkillRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        if (await _skills.ExistsByNameAsync(name, cancellationToken))
            throw new ConflictException($"Umiejętność '{name}' już istnieje.");

        var slug = await GenerateUniqueSlugAsync(name, cancellationToken);
        var skill = new Skill(name, slug);

        _skills.Add(skill);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(skill);
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, CancellationToken cancellationToken)
    {
        var baseSlug = SlugGenerator.Generate(name);
        if (baseSlug.Length == 0)
            baseSlug = "skill";

        var slug = baseSlug;
        var suffix = 2;
        while (await _skills.ExistsBySlugAsync(slug, cancellationToken))
            slug = $"{baseSlug}-{suffix++}";

        return slug;
    }

    private static SkillResponse MapToResponse(Skill skill) => new(skill.Id, skill.Name, skill.Slug);
}
