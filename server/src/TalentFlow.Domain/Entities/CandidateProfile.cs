using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Profil kandydata — 1:1 z AppUser (PK = UserId). Umiejętności trzymane w osobnej encji
/// CandidateSkill (zarządzanej przez serwis), nie jako nawigacja tutaj.
/// </summary>
public class CandidateProfile
{
    public Guid UserId { get; private set; } // PK = AppUser.Id
    public string? Headline { get; private set; }
    public string? Bio { get; private set; }
    public string? LocationCity { get; private set; }
    public int YearsOfExperience { get; private set; }
    public bool IsOpenToWork { get; private set; }
    public ProfileVisibility Visibility { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private CandidateProfile() { } // dla EF

    public CandidateProfile(Guid userId, DateTime now)
    {
        UserId = userId;
        YearsOfExperience = 0;
        IsOpenToWork = true;
        Visibility = ProfileVisibility.Public;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Update(
        string? headline, string? bio, string? locationCity,
        int yearsOfExperience, bool isOpenToWork, ProfileVisibility visibility, DateTime now)
    {
        Headline = headline;
        Bio = bio;
        LocationCity = locationCity;
        YearsOfExperience = yearsOfExperience;
        IsOpenToWork = isOpenToWork;
        Visibility = visibility;
        UpdatedAt = now;
    }
}
