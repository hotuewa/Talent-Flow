using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Auth;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Persistence;

namespace TalentFlow.Infrastructure.Identity;

public sealed class AuthService : IAuthService
{
    private const string PolicyVersion = "1.0";
    private const string InvalidCredentialsMessage = "Nieprawidłowy e-mail lub hasło.";

    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IEmailSender _emailSender;
    private readonly AppOptions _appOptions;

    public AuthService(
        UserManager<AppUser> userManager,
        AppDbContext db,
        IDateTimeProvider clock,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IEmailSender emailSender,
        AppOptions appOptions)
    {
        _userManager = userManager;
        _db = db;
        _clock = clock;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _emailSender = emailSender;
        _appOptions = appOptions;
    }

    public async Task<RegisteredUserResponse> RegisterCandidateAsync(
        RegisterCandidateRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = await CreateUserAsync(request, role: Roles.Candidate, request.Consents, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new RegisteredUserResponse(user.Id, user.Email!);
    }

    public async Task<RegisteredUserResponse> RegisterCompanyAsync(
        RegisterCompanyRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = await CreateUserAsync(request, role: Roles.Company, request.Consents, cancellationToken);

        var slug = await GenerateUniqueCompanySlugAsync(request.CompanyName, cancellationToken);
        var company = new Company(request.CompanyName.Trim(), slug);
        _db.Companies.Add(company);
        await _db.SaveChangesAsync(cancellationToken); // generuje company.Id

        _db.CompanyMemberships.Add(new CompanyMembership(company.Id, user.Id, CompanyRole.Owner));
        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new RegisteredUserResponse(user.Id, user.Email!);
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            throw new UnauthorizedException(InvalidCredentialsMessage);

        // Konto zanonimizowane (RODO) — logowanie zablokowane.
        if (user.DeletedAt is not null)
            throw new UnauthorizedException(InvalidCredentialsMessage);

        if (await _userManager.IsLockedOutAsync(user))
            throw new UnauthorizedException("Konto tymczasowo zablokowane po wielu nieudanych próbach. Spróbuj później.");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user); // inkrementuje licznik, blokuje po przekroczeniu progu
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var (companyId, companyRole) = await GetCompanyContextAsync(user.Id, cancellationToken);

        var access = _jwtTokenService.CreateAccessToken(user, roles, companyId, companyRole);
        var refresh = await _refreshTokenService.IssueAsync(user.Id, cancellationToken);

        var me = new MeResponse(
            user.Id,
            user.Email!,
            roles.ToArray(),
            $"{user.FirstName} {user.LastName}".Trim(),
            companyId,
            companyRole?.ToString());

        return new LoginResult(access.Token, access.ExpiresInSeconds, me, refresh.RawToken, refresh.ExpiresAtUtc);
    }

    public async Task<LoginResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await _refreshTokenService.GetByRawTokenAsync(refreshToken, cancellationToken);
        if (token is null)
            throw new UnauthorizedException("Nieprawidłowy token odświeżania.");

        if (token.RevokedAt is not null)
        {
            // Ponowne użycie unieważnionego tokenu → prawdopodobna kradzież → unieważnij całą rodzinę.
            await _refreshTokenService.RevokeAllActiveForUserAsync(token.UserId, cancellationToken);
            throw new UnauthorizedException("Wykryto ponowne użycie tokenu. Zaloguj się ponownie.");
        }

        if (token.ExpiresAt <= _clock.UtcNow)
            throw new UnauthorizedException("Token odświeżania wygasł. Zaloguj się ponownie.");

        var user = await _userManager.FindByIdAsync(token.UserId.ToString());
        if (user is null || user.DeletedAt is not null)
            throw new UnauthorizedException("Nieprawidłowy token odświeżania.");

        var newRefresh = await _refreshTokenService.RotateAsync(token, cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        var (companyId, companyRole) = await GetCompanyContextAsync(user.Id, cancellationToken);
        var access = _jwtTokenService.CreateAccessToken(user, roles, companyId, companyRole);

        var me = new MeResponse(
            user.Id, user.Email!, roles.ToArray(),
            $"{user.FirstName} {user.LastName}".Trim(), companyId, companyRole?.ToString());

        return new LoginResult(access.Token, access.ExpiresInSeconds, me, newRefresh.RawToken, newRefresh.ExpiresAtUtc);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
            return;

        var token = await _refreshTokenService.GetByRawTokenAsync(refreshToken, cancellationToken);
        if (token is not null && token.RevokedAt is null)
            await _refreshTokenService.RevokeAsync(token, cancellationToken);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        // Anty-enumeracja: zawsze sukces na zewnątrz; mail tylko gdy konto istnieje.
        if (user is null)
            return;

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = BuildLink("reset-password", request.Email, token);

        await _emailSender.SendAsync(
            request.Email,
            "Reset hasła — TalentFlow",
            $"Aby zresetować hasło, otwórz link:<br/><a href=\"{link}\">{link}</a>",
            cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            throw new ValidationException("token", "Nieprawidłowy lub wygasły token resetu.");

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
            throw MapPasswordChangeErrors(result);

        // Po zmianie hasła unieważniamy wszystkie aktywne sesje (refresh tokeny).
        await _refreshTokenService.RevokeAllActiveForUserAsync(user.Id, cancellationToken);
    }

    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            throw new ValidationException("token", "Nieprawidłowy lub wygasły token potwierdzenia.");

        var result = await _userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
            throw new ValidationException("token", "Nieprawidłowy lub wygasły token potwierdzenia.");
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            throw new UnauthorizedException("Nie znaleziono użytkownika.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            throw MapPasswordChangeErrors(result);

        await _refreshTokenService.RevokeAllActiveForUserAsync(user.Id, cancellationToken);
    }

    private string BuildLink(string path, string email, string token) =>
        $"{_appOptions.FrontendBaseUrl}/{path}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

    private static Exception MapPasswordChangeErrors(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code.Contains("Token", StringComparison.OrdinalIgnoreCase)))
            return new ValidationException("token", "Nieprawidłowy lub wygasły token.");

        if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
            return new ValidationException("currentPassword", "Obecne hasło jest nieprawidłowe.");

        var messages = result.Errors.Select(e => e.Description).ToArray();
        return new ValidationException(new Dictionary<string, string[]> { ["newPassword"] = messages });
    }

    private async Task<AppUser> CreateUserAsync(
        IRegistrationRequest request, string role, IReadOnlyList<ConsentInput> consents, CancellationToken cancellationToken)
    {
        var user = new AppUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            DateOfBirth = request.DateOfBirth,
            CreatedAt = _clock.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            throw MapIdentityErrors(createResult);

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
            throw MapIdentityErrors(roleResult);

        foreach (var consent in consents)
        {
            _db.ConsentRecords.Add(new ConsentRecord
            {
                UserId = user.Id,
                ConsentType = consent.Type,
                Granted = consent.Granted,
                DocumentVersion = PolicyVersion,
                Timestamp = _clock.UtcNow
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return user;
    }

    private async Task<(Guid? CompanyId, CompanyRole? Role)> GetCompanyContextAsync(Guid userId, CancellationToken cancellationToken)
    {
        var membership = await _db.CompanyMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.UserId == userId, cancellationToken);

        return membership is null ? (null, null) : (membership.CompanyId, membership.Role);
    }

    private async Task<string> GenerateUniqueCompanySlugAsync(string name, CancellationToken cancellationToken)
    {
        var baseSlug = SlugGenerator.Generate(name);
        if (baseSlug.Length == 0)
            baseSlug = "company";

        var slug = baseSlug;
        var suffix = 2;
        while (await _db.Companies.AnyAsync(c => c.Slug == slug, cancellationToken))
            slug = $"{baseSlug}-{suffix++}";

        return slug;
    }

    private static Exception MapIdentityErrors(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code.Contains("Duplicate", StringComparison.OrdinalIgnoreCase)))
            return new ConflictException("Konto z tym adresem e-mail już istnieje.");

        var messages = result.Errors.Select(e => e.Description).ToArray();
        return new ValidationException(new Dictionary<string, string[]> { ["password"] = messages });
    }
}
