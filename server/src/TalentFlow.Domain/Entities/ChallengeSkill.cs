namespace TalentFlow.Domain.Entities;

/// <summary>Umiejętność wymagana przez zadanie (M:N Challenge↔Skill). Klucz złożony.</summary>
public class ChallengeSkill
{
    public Guid ChallengeId { get; private set; }
    public Guid SkillId { get; private set; }

    public Skill? Skill { get; private set; } // nav do mapowania nazwy

    private ChallengeSkill() { } // dla EF

    public ChallengeSkill(Guid challengeId, Guid skillId)
    {
        ChallengeId = challengeId;
        SkillId = skillId;
    }
}
