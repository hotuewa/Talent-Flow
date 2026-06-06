using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain;

/// <summary>Limity wynikające z planu subskrypcji (pojedyncze źródło prawdy).</summary>
public static class PlanLimits
{
    public static int ActiveChallengeLimit(SubscriptionPlan plan) => plan switch
    {
        SubscriptionPlan.Free => 1,
        SubscriptionPlan.Pro => 10,
        SubscriptionPlan.Enterprise => int.MaxValue,
        _ => 1
    };
}
