using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Features.Companies;
using TalentFlow.Application.Features.Companies.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Authorize]
[Produces("application/json")]
public class InvitationsController : ControllerBase
{
    private readonly ICompanyService _companies;

    public InvitationsController(ICompanyService companies) => _companies = companies;

    /// <summary>Przyjęcie zaproszenia do firmy — tworzy członkostwo i nadaje rolę firmową.</summary>
    [HttpPost("/api/v1/invitations/accept")]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompanyResponse>> Accept(AcceptInvitationRequest request, CancellationToken cancellationToken)
        => Ok(await _companies.AcceptInvitationAsync(request, cancellationToken));
}
