using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Identity;

public record AccessToken(string Token, DateTime ExpiresAtUtc, int ExpiresInSeconds);

public interface IJwtTokenService
{
    AccessToken CreateAccessToken(
        AppUser user,
        IEnumerable<string> roles,
        Guid? companyId,
        CompanyRole? companyRole);
}
