using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Account.Dtos;

public record DeleteAccountRequest(string Password);

public record UpdateConsentRequest(ConsentType Type, bool Granted);

public record ConsentStateResponse(string Type, bool Granted, string DocumentVersion, DateTime Timestamp);

// ── Eksport danych (RODO art. 15/20) ────────────────────────────────────
public record AccountExportResponse(
    AccountExportUser User,
    AccountExportProfile? CandidateProfile,
    IReadOnlyList<ConsentStateResponse> Consents,
    IReadOnlyList<AccountExportSubmission> Submissions,
    IReadOnlyList<AccountExportMembership> CompanyMemberships);

public record AccountExportUser(
    Guid Id, string Email, string FirstName, string LastName, DateOnly DateOfBirth, DateTime CreatedAt);

public record AccountExportProfile(
    string? Headline, string? Bio, string? LocationCity, int YearsOfExperience,
    bool IsOpenToWork, string Visibility, IReadOnlyList<string> Skills);

public record AccountExportSubmission(
    Guid Id, Guid ChallengeId, string SolutionUrl, string Status, DateTime SubmittedAt);

public record AccountExportMembership(
    Guid CompanyId, string CompanyName, string Role, DateTime JoinedAt);
