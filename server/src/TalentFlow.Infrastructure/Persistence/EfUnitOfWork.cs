using TalentFlow.Application.Common;

namespace TalentFlow.Infrastructure.Persistence;

/// <summary>Implementacja Unit of Work oparta o AppDbContext.</summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(AppDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
