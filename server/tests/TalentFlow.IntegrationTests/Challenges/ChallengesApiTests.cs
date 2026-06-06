using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Challenges;

[Collection("Integration")]
public class ChallengesApiTests
{
    private readonly TalentFlowApiFactory _factory;

    public ChallengesApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    private static CreateChallengeRequest NewChallenge(string title) =>
        new(title, "Opis zadania testowego.", ChallengeDifficulty.Mid, null);

    [Fact]
    public async Task Company_creates_challenge_as_draft()
    {
        var client = await CompanyClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/challenges", NewChallenge($"Zadanie {Guid.NewGuid():N}"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ChallengeResponse>();
        Assert.Equal("Draft", body!.Status);
    }

    [Fact]
    public async Task Candidate_cannot_create_challenge_403()
    {
        var client = await CandidateClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/challenges", NewChallenge("Nielegalne"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Publish_then_second_publish_blocked_by_free_plan_limit()
    {
        var client = await CompanyClientAsync();

        var first = await CreateAsync(client, $"A {Guid.NewGuid():N}");
        var publishFirst = await client.PostAsync($"/api/v1/challenges/{first.Id}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, publishFirst.StatusCode);

        var second = await CreateAsync(client, $"B {Guid.NewGuid():N}");
        var publishSecond = await client.PostAsync($"/api/v1/challenges/{second.Id}/publish", content: null);
        Assert.Equal(HttpStatusCode.Forbidden, publishSecond.StatusCode);
    }

    [Fact]
    public async Task Published_challenge_appears_in_feed()
    {
        var client = await CompanyClientAsync();
        var title = $"Feed {Guid.NewGuid():N}";
        var created = await CreateAsync(client, title);
        (await client.PostAsync($"/api/v1/challenges/{created.Id}/publish", content: null)).EnsureSuccessStatusCode();

        var feed = await client.GetFromJsonAsync<Paginated<ChallengeResponse>>("/api/v1/challenges?pageSize=100");

        Assert.Contains(feed!.Items, c => c.Title == title && c.Status == "Published");
    }

    [Fact]
    public async Task Draft_not_visible_to_other_company_404()
    {
        var companyA = await CompanyClientAsync();
        var draft = await CreateAsync(companyA, $"Tajny draft {Guid.NewGuid():N}");

        var companyB = await CompanyClientAsync();
        var response = await companyB.GetAsync($"/api/v1/challenges/{draft.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<ChallengeResponse> CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/v1/challenges", NewChallenge(title));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ChallengeResponse>())!;
    }

    private Task<HttpClient> CompanyClientAsync()
    {
        var email = $"company_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCompanyRequest(email, "Sup3rTajneHaslo!", "Anna", "Nowak",
            new DateOnly(1990, 1, 1), Consents(), $"Firma {Guid.NewGuid():N}");
        return RegisterAndAuthenticateAsync("/api/v1/auth/register/company", register, email);
    }

    private Task<HttpClient> CandidateClientAsync()
    {
        var email = $"candidate_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCandidateRequest(email, "Sup3rTajneHaslo!", "Jan", "Kowalski",
            new DateOnly(2000, 1, 1), Consents());
        return RegisterAndAuthenticateAsync("/api/v1/auth/register/candidate", register, email);
    }

    private async Task<HttpClient> RegisterAndAuthenticateAsync<TRequest>(string registerPath, TRequest registerBody, string email)
    {
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync(registerPath, registerBody)).EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Sup3rTajneHaslo!"));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        return client;
    }
}
