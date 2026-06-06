using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Billing.Dtos;

public record PlanResponse(string Plan, int ActiveChallengeLimit);

public record SubscriptionResponse(string Plan, string Status, DateTime? CurrentPeriodEnd);

public record CreateCheckoutSessionRequest(SubscriptionPlan Plan, string SuccessUrl, string CancelUrl);

public record CheckoutSessionResponse(string Url);

public record CreatePortalSessionRequest(string ReturnUrl);

public record PortalSessionResponse(string Url);
