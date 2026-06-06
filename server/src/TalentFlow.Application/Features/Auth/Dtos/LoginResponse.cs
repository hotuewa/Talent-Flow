namespace TalentFlow.Application.Features.Auth.Dtos;

/// <summary>Ciało odpowiedzi logowania. Refresh token NIE jest tu — trafia do cookie HttpOnly.</summary>
public record LoginResponse(
    string AccessToken,
    int AccessTokenExpiresIn,
    string TokenType,
    MeResponse User);
