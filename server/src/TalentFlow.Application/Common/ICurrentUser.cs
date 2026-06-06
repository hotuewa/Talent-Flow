namespace TalentFlow.Application.Common;

/// <summary>
/// Abstrakcja aktualnie uwierzytelnionego użytkownika (czytana z claimów JWT).
/// Pozwala serwisom (Application) poznać usera/role/firmę bez dotykania HttpContext.
/// Implementacja w warstwie Api.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    Guid? CompanyId { get; }
    string? CompanyRole { get; }
    IReadOnlyList<string> Roles { get; }
}
