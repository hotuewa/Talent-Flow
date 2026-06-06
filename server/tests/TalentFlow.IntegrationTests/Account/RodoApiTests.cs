using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TalentFlow.Application.Features.Account.Dtos;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Account;

[Collection("Integration")]
public class RodoApiTests
{
    private const string Password = "Sup3rTajneHaslo!";

    private readonly TalentFlowApiFactory _factory;

    public RodoApiTests(TalentFlowApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Export_returns_user_data_and_consents()
    {
        var (client, email) = await CandidateClientAsync();

        var export = await client.GetFromJsonAsync<AccountExportResponse>("/api/v1/account/export");

        Assert.NotNull(export);
        Assert.Equal(email, export!.User.Email);
        Assert.Contains(export.Consents, c => c.Type == "Privacy" && c.Granted);
    }

    [Fact]
    public async Task Delete_with_correct_password_anonymizes_and_blocks_login()
    {
        var (client, email) = await CandidateClientAsync();

        var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/account")
        {
            Content = JsonContent.Create(new DeleteAccountRequest(Password))
        };
        var deleteResponse = await client.SendAsync(delete);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Konto zanonimizowane → logowanie oryginalnym e-mailem niemożliwe.
        var login = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Delete_with_wrong_password_returns_403()
    {
        var (client, _) = await CandidateClientAsync();

        var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/account")
        {
            Content = JsonContent.Create(new DeleteAccountRequest("ZleHaslo123!!"))
        };
        var response = await client.SendAsync(delete);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Update_consent_appends_and_is_reflected()
    {
        var (client, _) = await CandidateClientAsync();

        var update = await client.PutAsJsonAsync("/api/v1/account/consents",
            new UpdateConsentRequest(ConsentType.Marketing, true));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var consents = await client.GetFromJsonAsync<List<ConsentStateResponse>>("/api/v1/account/consents");
        Assert.Contains(consents!, c => c.Type == "Marketing" && c.Granted);
    }

    private async Task<(HttpClient Client, string Email)> CandidateClientAsync()
    {
        var email = $"rodo_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCandidateRequest(email, Password, "Jan", "Kowalski",
            new DateOnly(2000, 1, 1),
            new[] { new ConsentInput(ConsentType.Privacy, true), new ConsentInput(ConsentType.TermsOfService, true) });

        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/candidate", register)).EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        return (client, email);
    }
}
