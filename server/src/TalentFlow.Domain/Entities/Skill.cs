using TalentFlow.Domain.Common;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Kuratorowana umiejętność (np. „React", „C#"). Używana przez profile kandydatów
/// i wymagania zadań. Name jest unikalny (case-insensitive wg domyślnej kolacji SQL Server),
/// Slug — unikalny identyfikator do URL.
/// </summary>
public class Skill : BaseEntity
{
    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;

    private Skill() { } // dla EF Core

    public Skill(string name, string slug)
    {
        Name = name;
        Slug = slug;
    }
}
