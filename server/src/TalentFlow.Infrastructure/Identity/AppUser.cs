using Microsoft.AspNetCore.Identity;

namespace TalentFlow.Infrastructure.Identity;

/// <summary>
/// Tożsamość użytkownika (Identity). Encje domenowe odwołują się do niego przez Guid UserId
/// (Domain pozostaje wolny od zależności na Identity — decyzja Stage 5).
/// </summary>
public class AppUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public DateOnly DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>null = aktywny. Ustawiane przy anonimizacji konta (RODO, późniejszy etap).</summary>
    public DateTime? DeletedAt { get; set; }
}
