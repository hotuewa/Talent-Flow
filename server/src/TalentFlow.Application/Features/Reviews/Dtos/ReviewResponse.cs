namespace TalentFlow.Application.Features.Reviews.Dtos;

public record ReviewResponse(
    Guid Id,
    Guid SubmissionId,
    Guid ReviewerUserId,
    int Score,
    string? Comment,
    string Decision,
    DateTime CreatedAt);
