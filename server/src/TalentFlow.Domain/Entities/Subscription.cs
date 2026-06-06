using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Subskrypcja firmy. Provider-agnostyczna: zewnętrzne identyfikatory jako stringi, własne enumy.
/// Stan zmieniany WYŁĄCZNIE przez webhook providera (źródło prawdy o płatnościach). Kart nie dotykamy.
/// </summary>
public class Subscription : BaseEntity
{
    public Guid CompanyId { get; private set; }
    public SubscriptionPlan Plan { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public string Provider { get; private set; } = "Stripe";
    public string? ProviderCustomerId { get; private set; }
    public string? ProviderSubscriptionId { get; private set; }
    public DateTime? CurrentPeriodEnd { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Subscription() { } // dla EF

    public Subscription(Guid companyId, DateTime now)
    {
        CompanyId = companyId;
        Plan = SubscriptionPlan.Free;
        Status = SubscriptionStatus.None;
        UpdatedAt = now;
    }

    public void SetCustomer(string customerId, DateTime now)
    {
        ProviderCustomerId = customerId;
        UpdatedAt = now;
    }

    public void Apply(SubscriptionPlan plan, SubscriptionStatus status, string? subscriptionId, DateTime? currentPeriodEnd, DateTime now)
    {
        Plan = plan;
        Status = status;
        if (subscriptionId is not null) ProviderSubscriptionId = subscriptionId;
        CurrentPeriodEnd = currentPeriodEnd;
        UpdatedAt = now;
    }
}
