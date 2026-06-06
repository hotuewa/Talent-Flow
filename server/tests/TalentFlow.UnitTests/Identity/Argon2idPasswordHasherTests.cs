using Microsoft.AspNetCore.Identity;
using TalentFlow.Infrastructure.Identity;

namespace TalentFlow.UnitTests.Identity;

public class Argon2idPasswordHasherTests
{
    private readonly Argon2idPasswordHasher _sut = new();
    private readonly AppUser _user = new();

    [Fact]
    public void Hash_then_verify_correct_password_succeeds()
    {
        var hash = _sut.HashPassword(_user, "Sup3rTajneHaslo!");

        var result = _sut.VerifyHashedPassword(_user, hash, "Sup3rTajneHaslo!");

        Assert.Equal(PasswordVerificationResult.Success, result);
    }

    [Fact]
    public void Verify_wrong_password_fails()
    {
        var hash = _sut.HashPassword(_user, "Sup3rTajneHaslo!");

        var result = _sut.VerifyHashedPassword(_user, hash, "zleHaslo123!!");

        Assert.Equal(PasswordVerificationResult.Failed, result);
    }

    [Fact]
    public void Same_password_produces_different_hashes_due_to_random_salt()
    {
        var first = _sut.HashPassword(_user, "Sup3rTajneHaslo!");
        var second = _sut.HashPassword(_user, "Sup3rTajneHaslo!");

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nieprawidlowy-format")]
    [InlineData("$argon2id$v=19$m=19456,t=2,p=1$niepoprawnybase64$tez")]
    public void Verify_malformed_hash_fails(string malformed)
    {
        var result = _sut.VerifyHashedPassword(_user, malformed, "cokolwiek123!");

        Assert.Equal(PasswordVerificationResult.Failed, result);
    }
}
