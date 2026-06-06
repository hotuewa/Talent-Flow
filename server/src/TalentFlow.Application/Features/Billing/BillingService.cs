using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Billing.Dtos;
using TalentFlow.Domain;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Billing;

public sealed class BillingService : IBillingService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IPaymentGateway _gateway;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public BillingService(
        ISubscriptionRepository subscriptions, IPaymentGateway gateway,
        ICurrentUser currentUser, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _subscriptions = subscriptions;
        _gateway = gateway;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public IReadOnlyList<PlanResponse> GetPlans() =>
        Enum.GetValues<SubscriptionPlan>()
            .Select(p => new PlanResponse(p.ToString(), PlanLimits.ActiveChallengeLimit(p)))
            .ToList();

    public async Task<SubscriptionResponse> GetSubscriptionAsync(CancellationToken cancellationToken)
    {
        var companyId = RequireCompany();
        var sub = await _subscriptions.GetByCompanyAsync(companyId, cancellationToken);

        return sub is null
            ? new SubscriptionResponse(SubscriptionPlan.Free.ToString(), SubscriptionStatus.None.ToString(), null)
            : new SubscriptionResponse(sub.Plan.ToString(), sub.Status.ToString(), sub.CurrentPeriodEnd);
    }

    public async Task<CheckoutSessionResponse> CreateCheckoutSessionAsync(CreateCheckoutSessionRequest request, CancellationToken cancellationToken)
    {
        EnsureGatewayEnabled();
        var companyId = RequireCompany();

        var subscription = await _subscriptions.GetByCompanyAsync(companyId, cancellationToken);
        if (subscription is null)
        {
            subscription = new Subscription(companyId, _clock.UtcNow);
            _subscriptions.Add(subscription);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var url = await _gateway.CreateCheckoutSessionAsync(
            companyId, subscription.ProviderCustomerId, request.Plan, request.SuccessUrl, request.CancelUrl, cancellationToken);

        return new CheckoutSessionResponse(url);
    }

    public async Task<PortalSessionResponse> CreatePortalSessionAsync(CreatePortalSessionRequest request, CancellationToken cancellationToken)
    {
        EnsureGatewayEnabled();
        var companyId = RequireCompany();

        var subscription = await _subscriptions.GetByCompanyAsync(companyId, cancellationToken);
        if (subscription?.ProviderCustomerId is null)
            throw new ConflictException("Brak aktywnego konta płatności dla tej firmy.");

        var url = await _gateway.CreatePortalSessionAsync(subscription.ProviderCustomerId, request.ReturnUrl, cancellationToken);
        return new PortalSessionResponse(url);
    }

    public async Task HandleWebhookAsync(string payload, string signature, CancellationToken cancellationToken)
    {
        var evt = _gateway.ParseEvent(payload, signature);
        if (evt is null)
            throw new ValidationException("signature", "Nieprawidłowy podpis lub nieobsługiwane zdarzenie.");

        if (evt.CompanyId is null)
            return; // zdarzenie bez kontekstu firmy — ignorujemy idempotentnie

        var subscription = await _subscriptions.GetByCompanyAsync(evt.CompanyId.Value, cancellationToken);
        if (subscription is null)
        {
            subscription = new Subscription(evt.CompanyId.Value, _clock.UtcNow);
            _subscriptions.Add(subscription);
        }

        if (evt.CustomerId is not null)
            subscription.SetCustomer(evt.CustomerId, _clock.UtcNow);

        subscription.Apply(evt.Plan, evt.Status, evt.SubscriptionId, evt.CurrentPeriodEnd, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureGatewayEnabled()
    {
        if (!_gateway.IsEnabled)
            throw new ServiceUnavailableException("Moduł płatności nie jest skonfigurowany.");
    }

    private Guid RequireCompany() =>
        _currentUser.CompanyId ?? throw new ForbiddenException("Wymagane konto firmowe.");
}
