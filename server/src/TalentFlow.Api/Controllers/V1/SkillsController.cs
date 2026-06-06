using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Application.Features.Skills.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/skills")]
[Produces("application/json")]
public class SkillsController : ControllerBase
{
    private readonly ISkillService _skills;

    public SkillsController(ISkillService skills) => _skills = skills;

    /// <summary>Lista / autouzupełnianie umiejętności (filtr po nazwie).</summary>
    [Authorize]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SkillResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SkillResponse>>> Search(
        [FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await _skills.SearchAsync(search, cancellationToken);
        return Ok(result);
    }

    /// <summary>Dodanie nowej umiejętności (kuracja — tylko Admin).</summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ProducesResponseType(typeof(SkillResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkillResponse>> Create(
        CreateSkillRequest request, CancellationToken cancellationToken)
    {
        var created = await _skills.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Search), new { search = created.Name }, created);
    }
}
