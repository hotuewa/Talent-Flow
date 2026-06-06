namespace TalentFlow.Application.Features.Challenges.Dtos;

public record ChallengeResponse(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string Title,
    string Description,
    string Difficulty,
    string Status,
    DateTime? PublishedAt,
    DateTime? Deadline,
    IReadOnlyList<ChallengeSkillResponse> Skills);

public record ChallengeSkillResponse(Guid SkillId, string Name);
