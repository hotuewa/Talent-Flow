using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class CandidateSkillConfiguration : IEntityTypeConfiguration<CandidateSkill>
{
    public void Configure(EntityTypeBuilder<CandidateSkill> builder)
    {
        builder.ToTable("CandidateSkills");
        builder.HasKey(cs => new { cs.CandidateUserId, cs.SkillId });
        builder.Property(cs => cs.Level).HasConversion<int>();

        builder.HasOne(cs => cs.Skill)
            .WithMany()
            .HasForeignKey(cs => cs.SkillId)
            .OnDelete(DeleteBehavior.Restrict); // umiejętności to dane słownikowe — nie kaskadujemy

        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(cs => cs.CandidateUserId)
            .OnDelete(DeleteBehavior.Cascade); // usunięcie profilu usuwa jego umiejętności
    }
}
