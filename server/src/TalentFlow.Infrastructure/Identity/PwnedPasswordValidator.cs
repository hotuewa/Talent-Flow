using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace TalentFlow.Infrastructure.Identity;

/// <summary>
/// Walidator haseł sprawdzający HaveIBeenPwned (model k-anonimowości: wysyłamy tylko 5-znakowy
/// prefiks SHA-1, nigdy hasła). Fail-open: gdy HIBP niedostępne, NIE blokujemy rejestracji.
/// </summary>
public sealed class PwnedPasswordValidator : IPasswordValidator<AppUser>
{
    public const string HttpClientName = "hibp";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PwnedPasswordValidator> _logger;

    public PwnedPasswordValidator(IHttpClientFactory httpClientFactory, ILogger<PwnedPasswordValidator> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password)
    {
        if (string.IsNullOrEmpty(password))
            return IdentityResult.Success;

        try
        {
            var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));
            var prefix = hash[..5];
            var suffix = hash[5..];

            var client = _httpClientFactory.CreateClient(HttpClientName);
            var response = await client.GetStringAsync($"range/{prefix}");

            var isPwned = response
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Any(line => line.StartsWith(suffix, StringComparison.OrdinalIgnoreCase));

            return isPwned
                ? IdentityResult.Failed(new IdentityError
                {
                    Code = "PwnedPassword",
                    Description = "To hasło wystąpiło w znanych wyciekach danych. Wybierz inne."
                })
                : IdentityResult.Success;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "HIBP niedostępne — pomijam sprawdzenie hasła (fail-open).");
            return IdentityResult.Success;
        }
    }
}
