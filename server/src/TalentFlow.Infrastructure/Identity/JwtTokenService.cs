using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TalentFlow.Application.Common;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Identity;

/// <summary>
/// Tworzy podpisany (HS256) access token JWT. Claimy w krótkiej formie (sub/email/role/...),
/// spójnie z konfiguracją walidacji (MapInboundClaims=false, RoleClaimType="role").
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _clock;

    public JwtTokenService(JwtOptions options, IDateTimeProvider clock)
    {
        _options = options;
        _clock = clock;
    }

    public AccessToken CreateAccessToken(
        AppUser user, IEnumerable<string> roles, Guid? companyId, CompanyRole? companyRole)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("email", user.Email ?? string.Empty),
            new("name", $"{user.FirstName} {user.LastName}".Trim()),
            new("jti", Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
            claims.Add(new Claim("role", role));

        if (companyId.HasValue)
            claims.Add(new Claim("companyId", companyId.Value.ToString()));

        if (companyRole.HasValue)
            claims.Add(new Claim("companyRole", companyRole.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: credentials);

        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return new AccessToken(encoded, expires, (int)(expires - now).TotalSeconds);
    }
}
