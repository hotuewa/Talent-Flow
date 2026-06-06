using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Payments;

/// <summary>Domyślna bramka, gdy Stripe nie jest skonfigurowany (brak klucza). Endpointy płatności → 503.</summary>
public sealed class DisabledPaymentGateway : IPaymentGateway
{
    public bool IsEnabled => false;

    public Task<string> CreateCheckoutSessionAsync(
        Guid companyId, string? existingCustomerId, SubscriptionPlan plan, string successUrl, string cancelUrl, CancellationToken cancellationToken) =>
        throw new ServiceUnavailableException("Moduł płatności nie jest skonfigurowany.");

    public Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken) =>
        throw new ServiceUnavailableException("Moduł płatności nie jest skonfigurowany.");

    public PaymentWebhookEvent? ParseEvent(string payload, string signature) => null;
}
