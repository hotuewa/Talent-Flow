using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Account;
using TalentFlow.Application.Features.Account.Dtos;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Persistence;

namespace TalentFlow.Infrastructure.Identity;

public sealed class AccountService : IAccountService
{
    private const string PolicyVersion = "1.0";

    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IRefreshTokenService _refreshTokens;

    public AccountService(
        UserManager<AppUser> userManager, AppDbContext db,
        IDateTimeProvider clock, IRefreshTokenService refreshTokens)
    {
        _userManager = userManager;
        _db = db;
        _clock = clock;
        _refreshTokens = refreshTokens;
    }

    public async Task<AccountExportResponse> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("Użytkownik nie istnieje.");

        var consents = await GetConsentStatesAsync(userId, cancellationToken);

        AccountExportProfile? profile = null;
        var profileEntity = await _db.CandidateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profileEntity is not null)
        {
            var skillNames = await _db.CandidateSkills.AsNoTracking()
                .Where(cs => cs.CandidateUserId == userId)
                .Select(cs => cs.Skill!.Name)
                .ToListAsync(cancellationToken);

            profile = new AccountExportProfile(
                profileEntity.Headline, profileEntity.Bio, profileEntity.LocationCity,
                profileEntity.YearsOfExperience, profileEntity.IsOpenToWork, profileEntity.Visibility.ToString(), skillNames);
        }

        var submissionEntities = await _db.Submissions.AsNoTracking()
            .Where(s => s.CandidateUserId == userId).ToListAsync(cancellationToken);
        var submissions = submissionEntities
            .Select(s => new AccountExportSubmission(s.Id, s.ChallengeId, s.SolutionUrl, s.Status.ToString(), s.SubmittedAt))
            .ToList();

        var membershipEntities = await _db.CompanyMemberships.AsNoTracking()
            .Where(m => m.UserId == userId).ToListAsync(cancellationToken);
        var companyIds = membershipEntities.Select(m => m.CompanyId).ToList();
        var companyNames = await _db.Companies.AsNoTracking()
            .Where(c => companyIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var memberships = membershipEntities
            .Select(m => new AccountExportMembership(m.CompanyId, companyNames.GetValueOrDefault(m.CompanyId, string.Empty), m.Role.ToString(), m.JoinedAt))
            .ToList();

        var exportUser = new AccountExportUser(user.Id, user.Email!, user.FirstName, user.LastName, user.DateOfBirth, user.CreatedAt);
        return new AccountExportResponse(exportUser, profile, consents, submissions, memberships);
    }

    public async Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("Użytkownik nie istnieje.");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
            throw new ForbiddenException("Nieprawidłowe hasło — potwierdź usunięcie konta poprawnym hasłem.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Anonimizacja PII (RODO art. 17) — zachowujemy zgłoszenia jako „użytkownik usunięty".
        var anonymized = $"deleted-{user.Id:N}@anonymized.invalid";
        user.FirstName = "Anonimowy";
        user.LastName = "Użytkownik";
        user.DeletedAt = _clock.UtcNow;
        await _userManager.SetUserNameAsync(user, anonymized);
        await _userManager.SetEmailAsync(user, anonymized);

        var profile = await _db.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is not null)
        {
            profile.Update(null, null, null, 0, false, ProfileVisibility.Private, _clock.UtcNow);
            await _db.SaveChangesAsync(cancellationToken);
        }

        await _refreshTokens.RevokeAllActiveForUserAsync(userId, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public Task<IReadOnlyList<ConsentStateResponse>> GetConsentsAsync(Guid userId, CancellationToken cancellationToken) =>
        GetConsentStatesAsync(userId, cancellationToken);

    public async Task UpdateConsentAsync(Guid userId, UpdateConsentRequest request, CancellationToken cancellationToken)
    {
        // Append-only: cofnięcie/udzielenie zgody to nowy wiersz (historia zachowana).
        _db.ConsentRecords.Add(new ConsentRecord
        {
            UserId = userId,
            ConsentType = request.Type,
            Granted = request.Granted,
            DocumentVersion = PolicyVersion,
            Timestamp = _clock.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ConsentStateResponse>> GetConsentStatesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var all = await _db.ConsentRecords.AsNoTracking()
            .Where(c => c.UserId == userId).ToListAsync(cancellationToken);

        return all
            .GroupBy(c => c.ConsentType)
            .Select(g => g.OrderByDescending(c => c.Timestamp).First())
            .Select(c => new ConsentStateResponse(c.ConsentType.ToString(), c.Granted, c.DocumentVersion, c.Timestamp))
            .ToList();
    }
}
