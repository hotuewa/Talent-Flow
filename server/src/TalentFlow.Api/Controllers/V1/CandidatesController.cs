using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Candidates;
using TalentFlow.Application.Features.Candidates.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/candidates")]
[Produces("application/json")]
[Authorize]
public class CandidatesController : ControllerBase
{
    private readonly ICandidateService _candidates;

    public CandidatesController(ICandidateService candidates) => _candidates = candidates;

    /// <summary>Wyszukiwanie kandydatów przez firmę (tylko profile publiczne).</summary>
    [HttpGet]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(typeof(Paginated<CandidateListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Paginated<CandidateListItemResponse>>> Search(
        [FromQuery] bool? openToWork,
        [FromQuery] Guid? skillId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _candidates.SearchAsync(openToWork, skillId, page, pageSize, cancellationToken));

    [HttpGet("me")]
    [Authorize(Roles = Roles.Candidate)]
    [ProducesResponseType(typeof(CandidateProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CandidateProfileResponse>> GetMyProfile(CancellationToken cancellationToken)
        => Ok(await _candidates.GetMyProfileAsync(cancellationToken));

    [HttpPut("me")]
    [Authorize(Roles = Roles.Candidate)]
    [ProducesResponseType(typeof(CandidateProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CandidateProfileResponse>> UpdateMyProfile(
        UpdateCandidateProfileRequest request, CancellationToken cancellationToken)
        => Ok(await _candidates.UpdateMyProfileAsync(request, cancellationToken));

    [HttpPut("me/skills")]
    [Authorize(Roles = Roles.Candidate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetMySkills(
        SetCandidateSkillsRequest request, CancellationToken cancellationToken)
    {
        await _candidates.SetMySkillsAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Publiczny profil kandydata (prywatny → 404 dla innych niż właściciel).</summary>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(CandidateProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CandidateProfileResponse>> GetByUserId(Guid userId, CancellationToken cancellationToken)
        => Ok(await _candidates.GetByUserIdAsync(userId, cancellationToken));
}
