using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>Powiązanie użytkownika z firmą wraz z rolą firmową (Owner/Admin/Recruiter).</summary>
public class CompanyMembership : BaseEntity
{
    public Guid CompanyId { get; private set; }
    public Guid UserId { get; private set; }
    public CompanyRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    private CompanyMembership() { } // dla EF

    public CompanyMembership(Guid companyId, Guid userId, CompanyRole role)
    {
        CompanyId = companyId;
        UserId = userId;
        Role = role;
        JoinedAt = DateTime.UtcNow;
    }
}
