using TalentFlow.Application.Features.Skills.Dtos;

namespace TalentFlow.Application.Features.Skills;

public interface ISkillService
{
    Task<IReadOnlyList<SkillResponse>> SearchAsync(string? search, CancellationToken cancellationToken);
    Task<SkillResponse> CreateAsync(CreateSkillRequest request, CancellationToken cancellationToken);
}
