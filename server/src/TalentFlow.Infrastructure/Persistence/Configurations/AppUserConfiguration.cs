using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        // Tabela AspNetUsers jest już zmapowana przez IdentityDbContext — dokładamy nasze pola.
        builder.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.LastName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.DateOfBirth).HasColumnType("date");

        // TODO(usuwanie konta / RODO): globalny filtr HasQueryFilter(u => u.DeletedAt == null).
    }
}
