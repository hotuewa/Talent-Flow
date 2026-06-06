using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Application.Features.Submissions.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Submissions;

[Collection("Integration")]
public class SubmissionsApiTests
{
    private readonly TalentFlowApiFactory _factory;

    public SubmissionsApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Candidate_submits_to_published_challenge_201()
    {
        var company = await CompanyClientAsync();
        var challengeId = await CreatePublishedChallengeAsync(company);
        var candidate = await CandidateClientAsync();

        var response = await candidate.PostAsJsonAsync(
            $"/api/v1/challenges/{challengeId}/submissions",
            new CreateSubmissionRequest("https://github.com/me/repo", "Moje rozwiązanie"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SubmissionResponse>();
        Assert.Equal("Submitted", body!.Status);
    }

    [Fact]
    public async Task Candidate_submitting_twice_returns_409()
    {
        var company = await CompanyClientAsync();
        var challengeId = await CreatePublishedChallengeAsync(company);
        var candidate = await CandidateClientAsync();
        var request = new CreateSubmissionRequest("https://github.com/me/repo", null);

        await candidate.PostAsJsonAsync($"/api/v1/challenges/{challengeId}/submissions", request);
        var second = await candidate.PostAsJsonAsync($"/api/v1/challenges/{challengeId}/submissions", request);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Submitting_to_draft_challenge_returns_404()
    {
        var company = await CompanyClientAsync();
        var draftId = await CreateDraftChallengeAsync(company);
        var candidate = await CandidateClientAsync();

        var response = await candidate.PostAsJsonAsync(
            $"/api/v1/challenges/{draftId}/submissions",
            new CreateSubmissionRequest("https://github.com/me/repo", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Company_sees_submissions_for_own_challenge()
    {
        var company = await CompanyClientAsync();
        var challengeId = await CreatePublishedChallengeAsync(company);
        var candidate = await CandidateClientAsync();
        var solutionUrl = $"https://github.com/me/{Guid.NewGuid():N}";
        (await candidate.PostAsJsonAsync($"/api/v1/challenges/{challengeId}/submissions",
            new CreateSubmissionRequest(solutionUrl, null))).EnsureSuccessStatusCode();

        var list = await company.GetFromJsonAsync<Paginated<SubmissionResponse>>(
            $"/api/v1/challenges/{challengeId}/submissions");

        Assert.Contains(list!.Items, s => s.SolutionUrl == solutionUrl);
    }

    [Fact]
    public async Task Candidate_sees_own_submissions()
    {
        var company = await CompanyClientAsync();
        var challengeId = await CreatePublishedChallengeAsync(company);
        var candidate = await CandidateClientAsync();
        var solutionUrl = $"https://github.com/me/{Guid.NewGuid():N}";
        (await candidate.PostAsJsonAsync($"/api/v1/challenges/{challengeId}/submissions",
            new CreateSubmissionRequest(solutionUrl, null))).EnsureSuccessStatusCode();

        var mine = await candidate.GetFromJsonAsync<List<SubmissionResponse>>("/api/v1/candidates/me/submissions");

        Assert.Contains(mine!, s => s.SolutionUrl == solutionUrl);
    }

    private async Task<Guid> CreatePublishedChallengeAsync(HttpClient company)
    {
        var id = await CreateDraftChallengeAsync(company);
        (await company.PostAsync($"/api/v1/challenges/{id}/publish", content: null)).EnsureSuccessStatusCode();
        return id;
    }

    private static async Task<Guid> CreateDraftChallengeAsync(HttpClient company)
    {
        var response = await company.PostAsJsonAsync("/api/v1/challenges",
            new CreateChallengeRequest($"Zadanie {Guid.NewGuid():N}", "Opis.", ChallengeDifficulty.Mid, null));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ChallengeResponse>();
        return body!.Id;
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
