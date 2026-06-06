using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Zgłoszenie kandydata do zadania (link do rozwiązania + opcjonalne notatki).
/// Jeden kandydat = jedno zgłoszenie na zadanie (unikalny indeks ChallengeId+CandidateUserId).
/// </summary>
public class Submission : BaseEntity
{
    public Guid ChallengeId { get; private set; }
    public Guid CandidateUserId { get; private set; }
    public string SolutionUrl { get; private set; } = null!;
    public string? Notes { get; private set; }
    public SubmissionStatus Status { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>Nawigacja do mapowania/autoryzacji (właściciel = Challenge.CompanyId).</summary>
    public Challenge? Challenge { get; private set; }

    private Submission() { } // dla EF

    public Submission(Guid challengeId, Guid candidateUserId, string solutionUrl, string? notes, DateTime now)
    {
        ChallengeId = challengeId;
        CandidateUserId = candidateUserId;
        SolutionUrl = solutionUrl;
        Notes = notes;
        Status = SubmissionStatus.Submitted;
        SubmittedAt = now;
        UpdatedAt = now;
    }

    /// <summary>Zmiana statusu w wyniku oceny firmy.</summary>
    public void SetStatus(SubmissionStatus status, DateTime now)
    {
        Status = status;
        UpdatedAt = now;
    }
}
