using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Repositories;

public sealed class SubscriptionRepository : ISubscriptionRepository
{
    private readonly AppDbContext _db;

    public SubscriptionRepository(AppDbContext db) => _db = db;

    // Śledzony (webhook aktualizuje stan).
    public Task<Subscription?> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        _db.Subscriptions.FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);

    public void Add(Subscription subscription) => _db.Subscriptions.Add(subscription);
}
