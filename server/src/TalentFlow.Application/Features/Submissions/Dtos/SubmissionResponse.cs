namespace TalentFlow.Application.Features.Submissions.Dtos;

public record SubmissionResponse(
    Guid Id,
    Guid ChallengeId,
    string ChallengeTitle,
    Guid CandidateUserId,
    string SolutionUrl,
    string? Notes,
    string Status,
    DateTime SubmittedAt);
