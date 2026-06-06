using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>Umiejętność kandydata wraz z poziomem. Klucz złożony (CandidateUserId, SkillId).</summary>
public class CandidateSkill
{
    public Guid CandidateUserId { get; private set; }
    public Guid SkillId { get; private set; }
    public SkillLevel Level { get; private set; }

    public Skill? Skill { get; private set; } // nav do mapowania nazwy

    private CandidateSkill() { } // dla EF

    public CandidateSkill(Guid candidateUserId, Guid skillId, SkillLevel level)
    {
        CandidateUserId = candidateUserId;
        SkillId = skillId;
        Level = level;
    }
}
