using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/challenges")]
[Produces("application/json")]
[Authorize]
public class ChallengesController : ControllerBase
{
    private readonly IChallengeService _challenges;

    public ChallengesController(IChallengeService challenges) => _challenges = challenges;

    /// <summary>Publiczny feed opublikowanych zadań (filtr po trudności, paginacja).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(Paginated<ChallengeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Paginated<ChallengeResponse>>> GetFeed(
        [FromQuery] ChallengeDifficulty? difficulty,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _challenges.GetPublishedAsync(difficulty, page, pageSize, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ChallengeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChallengeResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await _challenges.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(typeof(ChallengeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ChallengeResponse>> Create(
        CreateChallengeRequest request, CancellationToken cancellationToken)
    {
        var created = await _challenges.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(typeof(ChallengeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ChallengeResponse>> Update(
        Guid id, UpdateChallengeRequest request, CancellationToken cancellationToken)
        => Ok(await _challenges.UpdateAsync(id, request, cancellationToken));

    /// <summary>Draft → twarde usunięcie; opublikowane/zamknięte → archiwizacja.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _challenges.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Draft → Published. Bramka planu (Free = 1 aktywne zadanie).</summary>
    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(typeof(ChallengeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ChallengeResponse>> Publish(Guid id, CancellationToken cancellationToken)
        => Ok(await _challenges.PublishAsync(id, cancellationToken));

    [HttpPost("{id:guid}/close")]
    [Authorize(Roles = Roles.Company)]
    [ProducesResponseType(typeof(ChallengeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ChallengeResponse>> Close(Guid id, CancellationToken cancellationToken)
        => Ok(await _challenges.CloseAsync(id, cancellationToken));
}
