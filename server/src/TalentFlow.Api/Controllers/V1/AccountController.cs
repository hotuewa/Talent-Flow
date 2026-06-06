using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Features.Account;
using TalentFlow.Application.Features.Account.Dtos;
using TalentFlow.Application.Features.Auth;
using TalentFlow.Application.Features.Auth.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/account")]
[Produces("application/json")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IAccountService _account;

    public AccountController(IAuthService auth, IAccountService account)
    {
        _auth = auth;
        _account = account;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue("sub")!);

    [HttpPatch("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await _auth.ChangePasswordAsync(CurrentUserId, request, cancellationToken);
        return NoContent();
    }

    /// <summary>RODO (art. 15/20): eksport danych osobowych użytkownika.</summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(AccountExportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountExportResponse>> Export(CancellationToken cancellationToken)
        => Ok(await _account.ExportAsync(CurrentUserId, cancellationToken));

    /// <summary>RODO (art. 17): usunięcie konta — anonimizacja PII, wymaga potwierdzenia hasłem.</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        await _account.DeleteAsync(CurrentUserId, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("consents")]
    [ProducesResponseType(typeof(IReadOnlyList<ConsentStateResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConsentStateResponse>>> GetConsents(CancellationToken cancellationToken)
        => Ok(await _account.GetConsentsAsync(CurrentUserId, cancellationToken));

    /// <summary>Zmiana zgody (append-only — zachowuje historię).</summary>
    [HttpPut("consents")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateConsent(UpdateConsentRequest request, CancellationToken cancellationToken)
    {
        await _account.UpdateConsentAsync(CurrentUserId, request, cancellationToken);
        return NoContent();
    }
}
