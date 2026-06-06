using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Wewnętrzna ocena zgłoszenia przez firmę (score + komentarz + decyzja).
/// Widoczna WYŁĄCZNIE dla firmy-właściciela — kandydat widzi jedynie zmianę statusu zgłoszenia.
/// </summary>
public class SubmissionReview : BaseEntity
{
    public Guid SubmissionId { get; private set; }
    public Guid ReviewerUserId { get; private set; }
    public int Score { get; private set; }
    public string? Comment { get; private set; }
    public ReviewDecision Decision { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SubmissionReview() { } // dla EF

    public SubmissionReview(Guid submissionId, Guid reviewerUserId, int score, string? comment, ReviewDecision decision, DateTime now)
    {
        SubmissionId = submissionId;
        ReviewerUserId = reviewerUserId;
        Score = score;
        Comment = comment;
        Decision = decision;
        CreatedAt = now;
    }
}
