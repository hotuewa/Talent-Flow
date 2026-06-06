using Microsoft.AspNetCore.Identity;

namespace TalentFlow.Infrastructure.Identity;

public class AppRole : IdentityRole<Guid>
{
    public AppRole() { }

    public AppRole(string name) : base(name) { }
}
