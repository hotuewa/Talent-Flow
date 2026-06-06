using TalentFlow.Application.Features.Account.Dtos;

namespace TalentFlow.Application.Features.Account;

/// <summary>
/// Operacje na koncie wynikające z RODO. Implementacja w Infrastructure
/// (UserManager + AppDbContext) — anonimizacja, eksport, zgody.
/// </summary>
public interface IAccountService
{
    Task<AccountExportResponse> ExportAsync(Guid userId, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConsentStateResponse>> GetConsentsAsync(Guid userId, CancellationToken cancellationToken);
    Task UpdateConsentAsync(Guid userId, UpdateConsentRequest request, CancellationToken cancellationToken);
}
