using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Challenges.Dtos;

public record CreateChallengeRequest(
    string Title,
    string Description,
    ChallengeDifficulty Difficulty,
    DateTime? Deadline,
    IReadOnlyList<Guid>? SkillIds = null);
