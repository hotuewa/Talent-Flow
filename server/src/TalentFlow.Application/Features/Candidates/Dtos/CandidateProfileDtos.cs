using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Candidates.Dtos;

public record UpdateCandidateProfileRequest(
    string? Headline,
    string? Bio,
    string? LocationCity,
    int YearsOfExperience,
    bool IsOpenToWork,
    ProfileVisibility Visibility);

public record CandidateSkillInput(Guid SkillId, SkillLevel Level);

public record SetCandidateSkillsRequest(IReadOnlyList<CandidateSkillInput> Skills);

public record CandidateSkillResponse(Guid SkillId, string Name, string Level);

public record CandidateProfileResponse(
    Guid UserId,
    string? Headline,
    string? Bio,
    string? LocationCity,
    int YearsOfExperience,
    bool IsOpenToWork,
    string Visibility,
    IReadOnlyList<CandidateSkillResponse> Skills);

public record CandidateListItemResponse(
    Guid UserId,
    string? Headline,
    string? LocationCity,
    int YearsOfExperience,
    bool IsOpenToWork);
