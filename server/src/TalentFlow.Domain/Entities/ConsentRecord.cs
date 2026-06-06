using TalentFlow.Domain.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Domain.Entities;

/// <summary>
/// Ślad zgody RODO. Append-only: cofnięcie zgody = NOWY wiersz z Granted=false,
/// nigdy nie nadpisujemy (zachowujemy pełną historię jako dowód zgodności).
/// </summary>
public class ConsentRecord : BaseEntity
{
    public Guid UserId { get; set; }
    public ConsentType ConsentType { get; set; }
    public bool Granted { get; set; }
    public string DocumentVersion { get; set; } = null!;
    public DateTime Timestamp { get; set; }
}
