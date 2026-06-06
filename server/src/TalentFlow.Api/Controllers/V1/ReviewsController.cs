using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Reviews;
using TalentFlow.Application.Features.Reviews.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Authorize(Roles = Roles.Company)]
[Produces("application/json")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    /// <summary>Firma ocenia zgłoszenie (score + decyzja → zmiana statusu zgłoszenia).</summary>
    [HttpPost("/api/v1/submissions/{submissionId:guid}/reviews")]
    [ProducesResponseType(typeof(ReviewResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewResponse>> Create(
        Guid submissionId, CreateReviewRequest request, CancellationToken cancellationToken)
    {
        var created = await _reviews.CreateAsync(submissionId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Oceny zgłoszenia — widoczne WYŁĄCZNIE dla firmy-właściciela (nie dla kandydata).</summary>
    [HttpGet("/api/v1/submissions/{submissionId:guid}/reviews")]
    [ProducesResponseType(typeof(IReadOnlyList<ReviewResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ReviewResponse>>> GetForSubmission(
        Guid submissionId, CancellationToken cancellationToken)
        => Ok(await _reviews.GetForSubmissionAsync(submissionId, cancellationToken));
}
