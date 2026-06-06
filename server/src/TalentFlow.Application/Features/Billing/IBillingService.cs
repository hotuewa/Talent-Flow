using TalentFlow.Application.Features.Billing.Dtos;

namespace TalentFlow.Application.Features.Billing;

public interface IBillingService
{
    IReadOnlyList<PlanResponse> GetPlans();
    Task<SubscriptionResponse> GetSubscriptionAsync(CancellationToken cancellationToken);
    Task<CheckoutSessionResponse> CreateCheckoutSessionAsync(CreateCheckoutSessionRequest request, CancellationToken cancellationToken);
    Task<PortalSessionResponse> CreatePortalSessionAsync(CreatePortalSessionRequest request, CancellationToken cancellationToken);
    Task HandleWebhookAsync(string payload, string signature, CancellationToken cancellationToken);
}
