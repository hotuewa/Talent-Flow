using System.Security.Claims;
using TalentFlow.Application.Common;

namespace TalentFlow.Api.Security;

/// <summary>Implementacja ICurrentUser czytająca claimy z bieżącego HttpContext.</summary>
public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirstValue("sub"), out var id) ? id : null;

    public Guid? CompanyId => Guid.TryParse(Principal?.FindFirstValue("companyId"), out var id) ? id : null;

    public string? CompanyRole => Principal?.FindFirstValue("companyRole");

    public IReadOnlyList<string> Roles =>
        Principal?.FindAll("role").Select(c => c.Value).ToList() ?? new List<string>();
}
