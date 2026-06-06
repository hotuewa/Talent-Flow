using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Account;

[Collection("Integration")]
public class AccountApiTests
{
    private const string OldPassword = "Sup3rTajneHaslo!";
    private const string NewPassword = "NoweMocneHaslo1!";

    private readonly HttpClient _client;

    public AccountApiTests(TalentFlowApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task ChangePassword_updates_credentials()
    {
        var email = await RegisterAndAuthenticateAsync();

        var change = await _client.PatchAsJsonAsync("/api/v1/account/password",
            new ChangePasswordRequest(OldPassword, NewPassword));
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        _client.DefaultRequestHeaders.Authorization = null;

        var loginNew = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, NewPassword));
        Assert.Equal(HttpStatusCode.OK, loginNew.StatusCode);

        var loginOld = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, OldPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, loginOld.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_with_wrong_current_returns_400()
    {
        await RegisterAndAuthenticateAsync();

        var change = await _client.PatchAsJsonAsync("/api/v1/account/password",
            new ChangePasswordRequest("ZleObecneHaslo1!", NewPassword));

        Assert.Equal(HttpStatusCode.BadRequest, change.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_without_token_returns_401()
    {
        var change = await _client.PatchAsJsonAsync("/api/v1/account/password",
            new ChangePasswordRequest(OldPassword, NewPassword));

        Assert.Equal(HttpStatusCode.Unauthorized, change.StatusCode);
    }

    private async Task<string> RegisterAndAuthenticateAsync()
    {
        var email = $"acc_{Guid.NewGuid():N}@test.local";
        var request = new RegisterCandidateRequest(email, OldPassword, "Jan", "Kowalski",
            new DateOnly(2000, 1, 1),
            new[] { new ConsentInput(ConsentType.Privacy, true), new ConsentInput(ConsentType.TermsOfService, true) });

        (await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request)).EnsureSuccessStatusCode();

        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, OldPassword));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        return email;
    }
}
