using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Application.Features.Billing.Dtos;

namespace TalentFlow.Api.Controllers.V1;

[ApiController]
[Route("api/v1/billing")]
[Produces("application/json")]
[Authorize]
public class BillingController : ControllerBase
{
    private readonly IBillingService _billing;

    public BillingController(IBillingService billing) => _billing = billing;

    /// <summary>Dostępne plany i ich limity.</summary>
    [AllowAnonymous]
    [HttpGet("plans")]
    [ProducesResponseType(typeof(IReadOnlyList<PlanResponse>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<PlanResponse>> Plans() => Ok(_billing.GetPlans());

    [Authorize(Roles = Roles.Company)]
    [HttpGet("subscription")]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SubscriptionResponse>> Subscription(CancellationToken cancellationToken)
        => Ok(await _billing.GetSubscriptionAsync(cancellationToken));

    /// <summary>Tworzy sesję Stripe Checkout (zwraca URL). Kart nie dotykamy.</summary>
    [Authorize(Roles = Roles.Company)]
    [HttpPost("checkout-session")]
    [ProducesResponseType(typeof(CheckoutSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CheckoutSessionResponse>> Checkout(CreateCheckoutSessionRequest request, CancellationToken cancellationToken)
        => Ok(await _billing.CreateCheckoutSessionAsync(request, cancellationToken));

    [Authorize(Roles = Roles.Company)]
    [HttpPost("portal-session")]
    [ProducesResponseType(typeof(PortalSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PortalSessionResponse>> Portal(CreatePortalSessionRequest request, CancellationToken cancellationToken)
        => Ok(await _billing.CreatePortalSessionAsync(request, cancellationToken));

    /// <summary>Webhook providera — autoryzacja przez podpis (Stripe-Signature), bez JWT i bez rate-limitu.</summary>
    [AllowAnonymous]
    [DisableRateLimiting]
    [HttpPost("webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["Stripe-Signature"].ToString();

        await _billing.HandleWebhookAsync(payload, signature, cancellationToken);
        return Ok();
    }
}
