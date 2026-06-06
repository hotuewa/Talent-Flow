using Stripe;
using Stripe.Checkout;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Payments;

/// <summary>
/// Implementacja Stripe (Stripe.net). UWAGA: ścieżki online wymagają realnych kluczy + Stripe test mode —
/// nie są pokryte testami integracyjnymi. Zweryfikuj zgodnie z dokumentacją Stripe / wersją Stripe.net
/// przy wdrożeniu. Mapowanie webhook → firma przez metadane sesji (companyId).
/// </summary>
public sealed class StripePaymentGateway : IPaymentGateway
{
    private readonly StripeOptions _options;

    public StripePaymentGateway(StripeOptions options)
    {
        _options = options;
        StripeConfiguration.ApiKey = options.SecretKey;
    }

    public bool IsEnabled => true;

    public async Task<string> CreateCheckoutSessionAsync(
        Guid companyId, string? existingCustomerId, SubscriptionPlan plan,
        string successUrl, string cancelUrl, CancellationToken cancellationToken)
    {
        var options = new SessionCreateOptions
        {
            Mode = "subscription",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Customer = existingCustomerId,
            LineItems = new List<SessionLineItemOptions>
            {
                new() { Price = PriceFor(plan), Quantity = 1 }
            },
            Metadata = new Dictionary<string, string> { ["companyId"] = companyId.ToString() },
            SubscriptionData = new SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string> { ["companyId"] = companyId.ToString() }
            }
        };

        var session = await new SessionService().CreateAsync(options, cancellationToken: cancellationToken);
        return session.Url;
    }

    public async Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken)
    {
        var options = new Stripe.BillingPortal.SessionCreateOptions { Customer = customerId, ReturnUrl = returnUrl };
        var session = await new Stripe.BillingPortal.SessionService().CreateAsync(options, cancellationToken: cancellationToken);
        return session.Url;
    }

    public PaymentWebhookEvent? ParseEvent(string payload, string signature)
    {
        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signature, _options.WebhookSecret);
        }
        catch (StripeException)
        {
            return null; // nieprawidłowy podpis
        }

        if (stripeEvent.Data.Object is not Subscription subscription)
            return null;

        var companyId = ParseCompanyId(subscription.Metadata);
        var priceId = subscription.Items?.Data?.FirstOrDefault()?.Price?.Id;

        return stripeEvent.Type switch
        {
            "customer.subscription.created" or "customer.subscription.updated" =>
                new PaymentWebhookEvent(companyId, subscription.CustomerId, subscription.Id,
                    PlanFromPriceId(priceId), MapStatus(subscription.Status), CurrentPeriodEnd: null),

            "customer.subscription.deleted" =>
                new PaymentWebhookEvent(companyId, subscription.CustomerId, subscription.Id,
                    SubscriptionPlan.Free, SubscriptionStatus.Canceled, CurrentPeriodEnd: null),

            _ => null
        };
    }

    private string PriceFor(SubscriptionPlan plan) => plan switch
    {
        SubscriptionPlan.Pro => _options.ProPriceId,
        SubscriptionPlan.Enterprise => _options.EnterprisePriceId,
        _ => throw new InvalidOperationException("Plan Free nie ma ceny w Stripe.")
    };

    private SubscriptionPlan PlanFromPriceId(string? priceId)
    {
        if (priceId == _options.EnterprisePriceId) return SubscriptionPlan.Enterprise;
        if (priceId == _options.ProPriceId) return SubscriptionPlan.Pro;
        return SubscriptionPlan.Free;
    }

    private static Guid? ParseCompanyId(IDictionary<string, string>? metadata) =>
        metadata is not null && metadata.TryGetValue("companyId", out var value) && Guid.TryParse(value, out var id)
            ? id
            : null;

    private static SubscriptionStatus MapStatus(string status) => status switch
    {
        "active" => SubscriptionStatus.Active,
        "trialing" => SubscriptionStatus.Trialing,
        "past_due" => SubscriptionStatus.PastDue,
        "canceled" => SubscriptionStatus.Canceled,
        _ => SubscriptionStatus.None
    };
}
