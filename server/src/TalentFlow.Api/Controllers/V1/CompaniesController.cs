using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Application.Features.Companies;
using TalentFlow.Application.Features.Companies.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/companies")]
[Produces("application/json")]
[Authorize]
public class CompaniesController : ControllerBase
{
    private readonly IChallengeService _challenges;
    private readonly ICompanyService _companies;

    public CompaniesController(IChallengeService challenges, ICompanyService companies)
    {
        _challenges = challenges;
        _companies = companies;
    }

    /// <summary>Publiczny profil firmy.</summary>
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompanyResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await _companies.GetByIdAsync(id, cancellationToken));

    [Authorize(Roles = Roles.Company)]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CompanyResponse>> GetMy(CancellationToken cancellationToken)
        => Ok(await _companies.GetMyAsync(cancellationToken));

    [Authorize(Roles = Roles.Company)]
    [HttpPatch("me")]
    [ProducesResponseType(typeof(CompanyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CompanyResponse>> UpdateMy(UpdateCompanyRequest request, CancellationToken cancellationToken)
        => Ok(await _companies.UpdateMyAsync(request, cancellationToken));

    [Authorize(Roles = Roles.Company)]
    [HttpGet("me/members")]
    [ProducesResponseType(typeof(IReadOnlyList<CompanyMemberResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CompanyMemberResponse>>> Members(CancellationToken cancellationToken)
        => Ok(await _companies.GetMembersAsync(cancellationToken));

    /// <summary>Zaproszenie rekrutera (Owner/Admin) — wysyła link z tokenem.</summary>
    [Authorize(Roles = Roles.Company)]
    [HttpPost("me/invitations")]
    [ProducesResponseType(typeof(InvitationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<InvitationResponse>> Invite(InviteRecruiterRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _companies.InviteAsync(request, cancellationToken));

    /// <summary>Zadania bieżącej firmy (z Draftami).</summary>
    [Authorize(Roles = Roles.Company)]
    [HttpGet("me/challenges")]
    [ProducesResponseType(typeof(IReadOnlyList<ChallengeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ChallengeResponse>>> MyChallenges(CancellationToken cancellationToken)
        => Ok(await _challenges.GetMyCompanyChallengesAsync(cancellationToken));
}
