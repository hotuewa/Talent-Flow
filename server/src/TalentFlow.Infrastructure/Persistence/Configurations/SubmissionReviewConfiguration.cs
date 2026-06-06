using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class SubmissionReviewConfiguration : IEntityTypeConfiguration<SubmissionReview>
{
    public void Configure(EntityTypeBuilder<SubmissionReview> builder)
    {
        builder.ToTable("SubmissionReviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();

        builder.Property(r => r.Comment).HasMaxLength(5000);
        builder.Property(r => r.Decision).HasConversion<int>();

        builder.HasIndex(r => r.SubmissionId);

        builder.HasOne<Submission>()
            .WithMany()
            .HasForeignKey(r => r.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Recenzenta anonimizujemy (nie kasujemy) — bez kaskady na AppUser.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.ReviewerUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
