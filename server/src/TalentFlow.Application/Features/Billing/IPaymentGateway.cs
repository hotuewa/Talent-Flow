using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Billing;

/// <summary>
/// Zdarzenie webhooka providera, znormalizowane do modelu domeny. CompanyId odczytywany
/// z metadanych sesji (mapowanie webhook → firma).
/// </summary>
public record PaymentWebhookEvent(
    Guid? CompanyId,
    string? CustomerId,
    string? SubscriptionId,
    SubscriptionPlan Plan,
    SubscriptionStatus Status,
    DateTime? CurrentPeriodEnd);

/// <summary>
/// Abstrakcja providera płatności (Stripe za interfejsem). Kart NIGDY nie dotykamy —
/// płatność po stronie providera (hosted checkout).
/// </summary>
public interface IPaymentGateway
{
    bool IsEnabled { get; }

    Task<string> CreateCheckoutSessionAsync(
        Guid companyId, string? existingCustomerId, SubscriptionPlan plan,
        string successUrl, string cancelUrl, CancellationToken cancellationToken);

    Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken);

    /// <summary>Weryfikuje podpis i parsuje zdarzenie. Null = nieprawidłowy podpis / nieobsługiwane.</summary>
    PaymentWebhookEvent? ParseEvent(string payload, string signature);
}
