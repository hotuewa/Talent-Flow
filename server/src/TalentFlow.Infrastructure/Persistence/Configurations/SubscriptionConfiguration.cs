using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("Subscriptions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();

        builder.Property(s => s.Plan).HasConversion<int>();
        builder.Property(s => s.Status).HasConversion<int>();
        builder.Property(s => s.Provider).IsRequired().HasMaxLength(50);
        builder.Property(s => s.ProviderCustomerId).HasMaxLength(100);
        builder.Property(s => s.ProviderSubscriptionId).HasMaxLength(100);

        builder.HasIndex(s => s.CompanyId).IsUnique(); // jedna subskrypcja na firmę

        builder.HasOne<Company>()
            .WithOne()
            .HasForeignKey<Subscription>(s => s.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
