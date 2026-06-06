namespace TalentFlow.Application.Features.Auth.Dtos;

/// <summary>
/// Wynik logowania zwracany przez serwis. Zawiera surowy refresh token + jego wygaśnięcie,
/// które kontroler (warstwa HTTP) zapisuje w cookie HttpOnly — serwis nie dotyka HTTP.
/// </summary>
public record LoginResult(
    string AccessToken,
    int AccessTokenExpiresIn,
    MeResponse User,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc);
