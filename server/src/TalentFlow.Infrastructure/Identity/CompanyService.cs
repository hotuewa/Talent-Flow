using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Companies;
using TalentFlow.Application.Features.Companies.Dtos;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Persistence;

namespace TalentFlow.Infrastructure.Identity;

public sealed class CompanyService : ICompanyService
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IEmailSender _emailSender;
    private readonly AppOptions _appOptions;

    public CompanyService(
        AppDbContext db, UserManager<AppUser> userManager, ICurrentUser currentUser,
        IDateTimeProvider clock, IEmailSender emailSender, AppOptions appOptions)
    {
        _db = db;
        _userManager = userManager;
        _currentUser = currentUser;
        _clock = clock;
        _emailSender = emailSender;
        _appOptions = appOptions;
    }

    public async Task<CompanyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null, cancellationToken);
        return company is null ? throw new NotFoundException("Firma nie istnieje.") : Map(company);
    }

    public async Task<CompanyResponse> GetMyAsync(CancellationToken cancellationToken) =>
        Map(await GetMyCompanyAsync(cancellationToken));

    public async Task<CompanyResponse> UpdateMyAsync(UpdateCompanyRequest request, CancellationToken cancellationToken)
    {
        RequireCompanyRole(Domain.Enums.CompanyRole.Owner, Domain.Enums.CompanyRole.Admin);

        var company = await GetMyCompanyAsync(cancellationToken);
        company.UpdateDetails(request.Description, request.WebsiteUrl);
        await _db.SaveChangesAsync(cancellationToken);
        return Map(company);
    }

    public async Task<IReadOnlyList<CompanyMemberResponse>> GetMembersAsync(CancellationToken cancellationToken)
    {
        var companyId = RequireCompanyId();

        var rows = await (
            from m in _db.CompanyMemberships.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.CompanyId == companyId
            select new { u.Id, u.Email, u.FirstName, u.LastName, m.Role, m.JoinedAt })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new CompanyMemberResponse(r.Id, r.Email!, r.FirstName, r.LastName, r.Role.ToString(), r.JoinedAt))
            .ToList();
    }

    public async Task<InvitationResponse> InviteAsync(InviteRecruiterRequest request, CancellationToken cancellationToken)
    {
        RequireCompanyRole(Domain.Enums.CompanyRole.Owner, Domain.Enums.CompanyRole.Admin);
        var companyId = RequireCompanyId();

        var rawToken = GenerateToken();
        var invitation = new CompanyInvitation(
            companyId, request.Email.Trim(), request.Role, Hash(rawToken),
            _currentUser.UserId!.Value, _clock.UtcNow.AddDays(7), _clock.UtcNow);

        _db.CompanyInvitations.Add(invitation);
        await _db.SaveChangesAsync(cancellationToken);

        var link = $"{_appOptions.FrontendBaseUrl}/accept-invitation?token={rawToken}";
        await _emailSender.SendAsync(request.Email, "Zaproszenie do firmy — TalentFlow",
            $"Zaproszono Cię jako rekrutera. Otwórz link:<br/><a href=\"{link}\">{link}</a>", cancellationToken);

        return new InvitationResponse(invitation.Id, invitation.Email, invitation.Role.ToString(), invitation.ExpiresAt);
    }

    public async Task<CompanyResponse> AcceptInvitationAsync(AcceptInvitationRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new ForbiddenException("Wymagane uwierzytelnienie.");
        var hash = Hash(request.Token);

        var invitation = await _db.CompanyInvitations.FirstOrDefaultAsync(i => i.TokenHash == hash, cancellationToken);
        if (invitation is null)
            throw new NotFoundException("Nieprawidłowe zaproszenie.");
        if (invitation.Status != InvitationStatus.Pending)
            throw new ConflictException("Zaproszenie nie jest już aktywne.");
        if (invitation.ExpiresAt < _clock.UtcNow)
            throw new ConflictException("Zaproszenie wygasło.");

        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("Użytkownik nie istnieje.");
        if (!string.Equals(user.Email, invitation.Email, StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException("Zaproszenie wystawiono na inny adres e-mail.");

        var alreadyMember = await _db.CompanyMemberships
            .AnyAsync(m => m.CompanyId == invitation.CompanyId && m.UserId == userId, cancellationToken);
        if (alreadyMember)
            throw new ConflictException("Jesteś już członkiem tej firmy.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        _db.CompanyMemberships.Add(new CompanyMembership(invitation.CompanyId, userId, invitation.Role));
        invitation.Accept(_clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        if (!await _userManager.IsInRoleAsync(user, Roles.Company))
            await _userManager.AddToRoleAsync(user, Roles.Company); // wymaga ponownego logowania, by trafiło do tokenu

        await transaction.CommitAsync(cancellationToken);

        var company = await _db.Companies.AsNoTracking().FirstAsync(c => c.Id == invitation.CompanyId, cancellationToken);
        return Map(company);
    }

    private async Task<Company> GetMyCompanyAsync(CancellationToken cancellationToken)
    {
        var companyId = RequireCompanyId();
        return await _db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new NotFoundException("Firma nie istnieje.");
    }

    private Guid RequireCompanyId() =>
        _currentUser.CompanyId ?? throw new ForbiddenException("Wymagane konto firmowe.");

    private void RequireCompanyRole(params CompanyRole[] allowed)
    {
        var hasRole = _currentUser.CompanyRole is not null
            && Enum.TryParse<CompanyRole>(_currentUser.CompanyRole, out var role)
            && allowed.Contains(role);

        if (!hasRole)
            throw new ForbiddenException("Brak wystarczających uprawnień w firmie do tej operacji.");
    }

    private static string GenerateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Hash(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static CompanyResponse Map(Company c) => new(c.Id, c.Name, c.Slug, c.Description, c.WebsiteUrl);
}
