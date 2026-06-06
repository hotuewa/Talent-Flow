namespace TalentFlow.Domain.Common;

/// <summary>
/// Bazowa encja z kluczem GUID. Id generuje EF Core (SQL Server: SequentialGuidValueGenerator)
/// — sekwencyjne GUID-y ograniczają fragmentację indeksu klastrowanego (decyzja ze Stage 3).
/// NIE ustawiamy Id ręcznie — inaczej tracimy sekwencyjność.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; }
}
