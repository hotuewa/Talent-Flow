using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalentFlow.Application.Common;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.Infrastructure.Persistence.Configurations;

public sealed class AppRoleConfiguration : IEntityTypeConfiguration<AppRole>
{
    // Stałe Id ról — używane też przy autoryzacji (Stage 7.5).
    public static readonly Guid CandidateRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid CompanyRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid AdminRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public void Configure(EntityTypeBuilder<AppRole> builder)
    {
        // Seed ról przez migrację (deterministyczny ConcurrencyStamp — stabilna migracja).
        builder.HasData(
            CreateRole(CandidateRoleId, Roles.Candidate),
            CreateRole(CompanyRoleId, Roles.Company),
            CreateRole(AdminRoleId, Roles.Admin));
    }

    private static AppRole CreateRole(Guid id, string name) => new()
    {
        Id = id,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id.ToString()
    };
}
