using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Zaproszenie rekrutera do firmy. Token przechowywany jako SHA-256 hash (nigdy raw).
/// </summary>
public class CompanyInvitation : BaseEntity
{
    public Guid CompanyId { get; private set; }
    public string Email { get; private set; } = null!;
    public CompanyRole Role { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public InvitationStatus Status { get; private set; }
    public Guid InvitedByUserId { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }

    private CompanyInvitation() { } // dla EF

    public CompanyInvitation(
        Guid companyId, string email, CompanyRole role, string tokenHash,
        Guid invitedByUserId, DateTime expiresAt, DateTime now)
    {
        CompanyId = companyId;
        Email = email;
        Role = role;
        TokenHash = tokenHash;
        InvitedByUserId = invitedByUserId;
        Status = InvitationStatus.Pending;
        ExpiresAt = expiresAt;
        CreatedAt = now;
    }

    public void Accept(DateTime now)
    {
        Status = InvitationStatus.Accepted;
        AcceptedAt = now;
    }
}
