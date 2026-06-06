using System.IdentityModel.Tokens.Jwt;
using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.UnitTests.Auth;

public class JwtTokenServiceTests
{
    [Fact]
    public void CreateAccessToken_includes_expected_claims_and_expiry()
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

        var options = new JwtOptions
        {
            Issuer = "talentflow",
            Audience = "talentflow-client",
            SigningKey = "test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz",
            AccessTokenMinutes = 15
        };
        var sut = new JwtTokenService(options, clock);
        var user = new AppUser { Id = Guid.NewGuid(), Email = "jan@test.local", FirstName = "Jan", LastName = "Kowalski" };
        var companyId = Guid.NewGuid();

        var result = sut.CreateAccessToken(user, new[] { "Company" }, companyId, CompanyRole.Owner);

        Assert.Equal(900, result.ExpiresInSeconds);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Equal("talentflow", jwt.Issuer);
        Assert.Equal(user.Id.ToString(), jwt.Claims.First(c => c.Type == "sub").Value);
        Assert.Equal("jan@test.local", jwt.Claims.First(c => c.Type == "email").Value);
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Company");
        Assert.Equal(companyId.ToString(), jwt.Claims.First(c => c.Type == "companyId").Value);
        Assert.Equal("Owner", jwt.Claims.First(c => c.Type == "companyRole").Value);
    }
}
