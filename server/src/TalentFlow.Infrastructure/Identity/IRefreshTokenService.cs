namespace TalentFlow.Infrastructure.Identity;

public record IssuedRefreshToken(string RawToken, DateTime ExpiresAtUtc);

public interface IRefreshTokenService
{
    /// <summary>Tworzy nowy refresh token, zapisuje jego SHA-256 hash i zwraca surową wartość (do cookie).</summary>
    Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Znajduje (śledzony) token po surowej wartości — przez hash. Null gdy brak.</summary>
    Task<RefreshToken?> GetByRawTokenAsync(string rawToken, CancellationToken cancellationToken);

    /// <summary>Rotacja: unieważnia bieżący token i wydaje następcę (linkując ReplacedByTokenId).</summary>
    Task<IssuedRefreshToken> RotateAsync(RefreshToken current, CancellationToken cancellationToken);

    Task RevokeAsync(RefreshToken token, CancellationToken cancellationToken);

    /// <summary>Unieważnia wszystkie aktywne tokeny użytkownika (wykrycie kradzieży / wymuszenie re-logowania).</summary>
    Task RevokeAllActiveForUserAsync(Guid userId, CancellationToken cancellationToken);
}
