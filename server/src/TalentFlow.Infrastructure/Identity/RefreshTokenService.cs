using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Common;
using TalentFlow.Infrastructure.Persistence;

namespace TalentFlow.Infrastructure.Identity;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly AppDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly JwtOptions _options;

    public RefreshTokenService(AppDbContext db, IDateTimeProvider clock, JwtOptions options)
    {
        _db = db;
        _clock = clock;
        _options = options;
    }

    public async Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rawToken = GenerateRawToken();
        var expiresAt = _clock.UtcNow.AddDays(_options.RefreshTokenDays);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(rawToken),
            CreatedAt = _clock.UtcNow,
            ExpiresAt = expiresAt
        });
        await _db.SaveChangesAsync(cancellationToken);

        return new IssuedRefreshToken(rawToken, expiresAt);
    }

    public Task<RefreshToken?> GetByRawTokenAsync(string rawToken, CancellationToken cancellationToken)
    {
        var hash = Hash(rawToken);
        return _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
    }

    public async Task<IssuedRefreshToken> RotateAsync(RefreshToken current, CancellationToken cancellationToken)
    {
        var rawToken = GenerateRawToken();
        var replacement = new RefreshToken
        {
            UserId = current.UserId,
            TokenHash = Hash(rawToken),
            CreatedAt = _clock.UtcNow,
            ExpiresAt = _clock.UtcNow.AddDays(_options.RefreshTokenDays)
        };

        _db.RefreshTokens.Add(replacement);
        current.RevokedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken); // atomowo: revoke bieżącego + utworzenie następcy

        // Link do następcy (audyt łańcucha rotacji) — niekrytyczny, wykrycie reuse opiera się o RevokedAt.
        current.ReplacedByTokenId = replacement.Id;
        await _db.SaveChangesAsync(cancellationToken);

        return new IssuedRefreshToken(rawToken, replacement.ExpiresAt);
    }

    public async Task RevokeAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        token.RevokedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllActiveForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
            token.RevokedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Surowy token w formie base64url (bezpieczny w cookie — bez +, /, =).</summary>
    internal static string GenerateRawToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    internal static string Hash(string rawToken) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
