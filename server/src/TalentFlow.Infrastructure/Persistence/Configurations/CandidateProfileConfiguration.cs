using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class CandidateProfileConfiguration : IEntityTypeConfiguration<CandidateProfile>
{
    public void Configure(EntityTypeBuilder<CandidateProfile> builder)
    {
        builder.ToTable("CandidateProfiles");
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).ValueGeneratedNever(); // = AppUser.Id (1:1)

        builder.Property(p => p.Headline).HasMaxLength(200);
        builder.Property(p => p.Bio).HasMaxLength(5000);
        builder.Property(p => p.LocationCity).HasMaxLength(100);
        builder.Property(p => p.Visibility).HasConversion<int>();

        builder.HasIndex(p => p.IsOpenToWork);

        builder.HasOne<AppUser>()
            .WithOne()
            .HasForeignKey<CandidateProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
