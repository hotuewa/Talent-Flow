using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class ChallengeSkillConfiguration : IEntityTypeConfiguration<ChallengeSkill>
{
    public void Configure(EntityTypeBuilder<ChallengeSkill> builder)
    {
        builder.ToTable("ChallengeSkills");
        builder.HasKey(cs => new { cs.ChallengeId, cs.SkillId });

        builder.HasOne(cs => cs.Skill)
            .WithMany()
            .HasForeignKey(cs => cs.SkillId)
            .OnDelete(DeleteBehavior.Restrict); // umiejętności słownikowe — bez kaskady

        builder.HasOne<Challenge>()
            .WithMany()
            .HasForeignKey(cs => cs.ChallengeId)
            .OnDelete(DeleteBehavior.Cascade); // usunięcie zadania usuwa powiązania
    }
}
