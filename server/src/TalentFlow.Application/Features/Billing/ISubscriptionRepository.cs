using TalentFlow.Domain.Entities;

namespace TalentFlow.Application.Features.Billing;

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken);
    void Add(Subscription subscription);
}
