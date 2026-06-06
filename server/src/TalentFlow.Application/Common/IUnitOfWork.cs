namespace TalentFlow.Application.Common;

/// <summary>
/// Abstrakcja zatwierdzania zmian (Unit of Work). Pozwala serwisom commitować transakcję
/// bez wiedzy o EF Core. Implementacja w Infrastructure opakowuje AppDbContext.SaveChangesAsync.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
