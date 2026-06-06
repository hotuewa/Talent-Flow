using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TalentFlow.Api.Extensions;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Auth;
using TalentFlow.Application.Features.Auth.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitingExtensions.AuthPolicy)] // ostrzejszy limit na endpointach uwierzytelniania
public class AuthController : ControllerBase
{
    private const string RefreshCookieName = "refreshToken";
    private const string RefreshCookiePath = "/api/v1/auth";

    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    // TODO(Stage 7.7): rate limiting (rejestracja: 5/godz/IP).
    [HttpPost("register/candidate")]
    [ProducesResponseType(typeof(RegisteredUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisteredUserResponse>> RegisterCandidate(
        RegisterCandidateRequest request, CancellationToken cancellationToken)
    {
        var result = await _auth.RegisterCandidateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("register/company")]
    [ProducesResponseType(typeof(RegisteredUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisteredUserResponse>> RegisterCompany(
        RegisterCompanyRequest request, CancellationToken cancellationToken)
    {
        var result = await _auth.RegisterCompanyAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    // TODO(Stage 7.7): rate limiting ostry (5/15 min na IP+email).
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _auth.LoginAsync(request, cancellationToken);
        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);

        return Ok(new LoginResponse(result.AccessToken, result.AccessTokenExpiresIn, "Bearer", result.User));
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrEmpty(refreshToken))
            throw new UnauthorizedException("Brak tokenu odświeżania.");

        var result = await _auth.RefreshAsync(refreshToken, cancellationToken);
        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);

        return Ok(new LoginResponse(result.AccessToken, result.AccessTokenExpiresIn, "Bearer", result.User));
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshCookieName];
        await _auth.LogoutAsync(refreshToken, cancellationToken);

        Response.Cookies.Delete(RefreshCookieName, new CookieOptions { Path = RefreshCookiePath });
        return NoContent();
    }

    // TODO(Stage 7.7): rate limiting ostry (3/godz na IP+email).
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        // Zawsze 204 — anty-enumeracja (nie ujawniamy, czy konto istnieje).
        await _auth.ForgotPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _auth.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("confirm-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        await _auth.ConfirmEmailAsync(request, cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(MeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<MeResponse> Me()
    {
        var id = Guid.Parse(User.FindFirstValue("sub")!);
        var email = User.FindFirstValue("email") ?? string.Empty;
        var displayName = User.FindFirstValue("name") ?? string.Empty;
        var roles = User.FindAll("role").Select(c => c.Value).ToArray();

        var companyIdClaim = User.FindFirstValue("companyId");
        Guid? companyId = companyIdClaim is null ? null : Guid.Parse(companyIdClaim);
        var companyRole = User.FindFirstValue("companyRole");

        return Ok(new MeResponse(id, email, roles, displayName, companyId, companyRole));
    }

    private void SetRefreshCookie(string refreshToken, DateTime expiresAtUtc)
    {
        Response.Cookies.Append(RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = RefreshCookiePath,
            Expires = new DateTimeOffset(expiresAtUtc, TimeSpan.Zero)
        });
    }
}
