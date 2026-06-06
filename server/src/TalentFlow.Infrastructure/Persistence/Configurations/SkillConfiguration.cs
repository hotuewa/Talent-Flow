using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("Skills");
        builder.HasKey(s => s.Id);

        // Domyślnie EF (SQL Server) generuje sekwencyjny GUID — jawnie dla czytelności.
        builder.Property(s => s.Id).ValueGeneratedOnAdd();

        builder.Property(s => s.Name).IsRequired().HasMaxLength(50);
        builder.Property(s => s.Slug).IsRequired().HasMaxLength(60);

        builder.HasIndex(s => s.Name).IsUnique();
        builder.HasIndex(s => s.Slug).IsUnique();
    }
}
