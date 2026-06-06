using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Zadanie (wyzwanie) publikowane przez firmę. Cykl życia: Draft → Published → Closed (→ Archived).
/// Walidację przejść wykonuje serwis aplikacyjny; metody domenowe wykonują samą mutację.
/// Umiejętności wymagane (M:N) dochodzą w kolejnym pod-slice.
/// </summary>
public class Challenge : BaseEntity
{
    public Guid CompanyId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public ChallengeDifficulty Difficulty { get; private set; }
    public ChallengeStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public DateTime? Deadline { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>Nawigacja do mapowania nazwy firmy (ładowana przez Include).</summary>
    public Company? Company { get; private set; }

    private Challenge() { } // dla EF

    public Challenge(
        Guid companyId, Guid createdByUserId, string title, string description,
        ChallengeDifficulty difficulty, DateTime? deadline, DateTime now)
    {
        CompanyId = companyId;
        CreatedByUserId = createdByUserId;
        Title = title;
        Description = description;
        Difficulty = difficulty;
        Deadline = deadline;
        Status = ChallengeStatus.Draft;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public bool IsDraft => Status == ChallengeStatus.Draft;
    public bool IsPublished => Status == ChallengeStatus.Published;

    public void Publish(DateTime now)
    {
        Status = ChallengeStatus.Published;
        PublishedAt = now;
        UpdatedAt = now;
    }

    public void Close(DateTime now)
    {
        Status = ChallengeStatus.Closed;
        UpdatedAt = now;
    }

    public void UpdateDetails(string title, string description, ChallengeDifficulty difficulty, DateTime? deadline, DateTime now)
    {
        Title = title;
        Description = description;
        Difficulty = difficulty;
        Deadline = deadline;
        UpdatedAt = now;
    }

    public void Archive(DateTime now)
    {
        Status = ChallengeStatus.Archived;
        UpdatedAt = now;
    }
}
