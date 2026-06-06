using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submissions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();

        builder.Property(s => s.SolutionUrl).IsRequired().HasMaxLength(2048);
        builder.Property(s => s.Notes).HasMaxLength(5000);
        builder.Property(s => s.Status).HasConversion<int>();

        // Jeden kandydat = jedno zgłoszenie na zadanie.
        builder.HasIndex(s => new { s.ChallengeId, s.CandidateUserId }).IsUnique();
        builder.HasIndex(s => s.CandidateUserId);

        builder.HasOne(s => s.Challenge)
            .WithMany()
            .HasForeignKey(s => s.ChallengeId)
            .OnDelete(DeleteBehavior.Cascade);

        // Kandydata anonimizujemy (nie kasujemy) — bez kaskady na AppUser.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(s => s.CandidateUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
