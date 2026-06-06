using TalentFlow.Application.Features.Auth.Dtos;

namespace TalentFlow.Application.Features.Auth;

/// <summary>
/// Use-case'y uwierzytelniania. Implementacja w Infrastructure (używa UserManager/AppUser),
/// zgodnie z kierunkiem zależności (Infrastructure → Application).
/// </summary>
public interface IAuthService
{
    Task<RegisteredUserResponse> RegisterCandidateAsync(RegisterCandidateRequest request, CancellationToken cancellationToken);
    Task<RegisteredUserResponse> RegisterCompanyAsync(RegisterCompanyRequest request, CancellationToken cancellationToken);
    Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    /// <summary>Rotuje refresh token i wydaje nowy access token. Wykrywa ponowne użycie.</summary>
    Task<LoginResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>Unieważnia podany refresh token (idempotentnie).</summary>
    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken);

    /// <summary>Inicjuje reset hasła (wysyła link). Zawsze „sukces" — anty-enumeracja.</summary>
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);

    /// <summary>Resetuje hasło tokenem + unieważnia wszystkie sesje.</summary>
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);

    Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken);

    /// <summary>Zmiana hasła przez zalogowanego użytkownika + unieważnienie wszystkich sesji.</summary>
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
}
