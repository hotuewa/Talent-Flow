using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Reviews.Dtos;

public record CreateReviewRequest(int Score, string? Comment, ReviewDecision Decision);
