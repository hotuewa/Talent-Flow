using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Submissions;
using TalentFlow.Application.Features.Submissions.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Authorize]
[Produces("application/json")]
public class SubmissionsController : ControllerBase
{
    private readonly ISubmissionService _submissions;

    public SubmissionsController(ISubmissionService submissions) => _submissions = submissions;

    /// <summary>Kandydat zgłasza rozwiązanie do opublikowanego zadania.</summary>
    [HttpPost("/api/v1/challenges/{challengeId:guid}/submissions")]
    [Authorize(Roles = Roles.Candidate)]
    [ProducesResponseType(typeof(SubmissionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmissionResponse>> Submit(
        Guid challengeId, CreateSubmissionRequest request, CancellationToken cancellationToken)
    {
        var created = await _submissions.SubmitAsync(challengeId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Firma przegląda zgłoszenia do swojego zadania.</summary>
    [HttpGet("/api/v1/challenges/{challengeId:guid}/submissions")]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(typeof(Paginated<SubmissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Paginated<SubmissionResponse>>> ListForChallenge(
        Guid challengeId,
        [FromQuery] SubmissionStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _submissions.GetForChallengeAsync(challengeId, status, page, pageSize, cancellationToken));

    /// <summary>Pojedyncze zgłoszenie — widoczne dla autora lub firmy-właściciela zadania.</summary>
    [HttpGet("/api/v1/submissions/{id:guid}")]
    [ProducesResponseType(typeof(SubmissionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmissionResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await _submissions.GetByIdAsync(id, cancellationToken));

    /// <summary>Własne zgłoszenia kandydata.</summary>
    [HttpGet("/api/v1/candidates/me/submissions")]
    [Authorize(Roles = Roles.Candidate)]
    [ProducesResponseType(typeof(IReadOnlyList<SubmissionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubmissionResponse>>> MySubmissions(CancellationToken cancellationToken)
        => Ok(await _submissions.GetMyAsync(cancellationToken));
}
