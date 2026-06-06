namespace TalentFlow.Infrastructure.Identity;

/// <summary>
/// Refresh token przechowywany jako SHA-256 hash (nigdy raw). Rotacja: użyty token jest
/// unieważniany i wskazuje następcę (ReplacedByTokenId), co umożliwia wykrycie ponownego użycia.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }

    public bool IsActive => RevokedAt is null && DateTime.UtcNow < ExpiresAt;
}
