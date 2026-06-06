using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Application.Features.Reviews.Dtos;
using TalentFlow.Application.Features.Submissions.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Reviews;

[Collection("Integration")]
public class ReviewsApiTests
{
    private readonly TalentFlowApiFactory _factory;

    public ReviewsApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Company_reviews_submission_and_status_becomes_shortlisted()
    {
        var (company, candidate, submissionId) = await SetupSubmissionAsync();

        var review = await company.PostAsJsonAsync($"/api/v1/submissions/{submissionId}/reviews",
            new CreateReviewRequest(85, "Solidne", ReviewDecision.Shortlist));
        Assert.Equal(HttpStatusCode.Created, review.StatusCode);

        // Kandydat widzi ZMIANĘ STATUSU (nie wewnętrzną ocenę).
        var submission = await candidate.GetFromJsonAsync<SubmissionResponse>($"/api/v1/submissions/{submissionId}");
        Assert.Equal("Shortlisted", submission!.Status);
    }

    [Fact]
    public async Task Candidate_cannot_create_review_403()
    {
        var (_, candidate, submissionId) = await SetupSubmissionAsync();

        var response = await candidate.PostAsJsonAsync($"/api/v1/submissions/{submissionId}/reviews",
            new CreateReviewRequest(50, null, ReviewDecision.Reject));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Candidate_cannot_read_reviews_403()
    {
        var (_, candidate, submissionId) = await SetupSubmissionAsync();

        var response = await candidate.GetAsync($"/api/v1/submissions/{submissionId}/reviews");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Company_reads_reviews_of_own_submission()
    {
        var (company, _, submissionId) = await SetupSubmissionAsync();
        await company.PostAsJsonAsync($"/api/v1/submissions/{submissionId}/reviews",
            new CreateReviewRequest(70, "OK", ReviewDecision.Shortlist));

        var reviews = await company.GetFromJsonAsync<List<ReviewResponse>>($"/api/v1/submissions/{submissionId}/reviews");

        Assert.Contains(reviews!, r => r.Score == 70 && r.Decision == "Shortlist");
    }

    [Fact]
    public async Task Other_company_cannot_review_foreign_submission_404()
    {
        var (_, _, submissionId) = await SetupSubmissionAsync();
        var otherCompany = await CompanyClientAsync();

        var response = await otherCompany.PostAsJsonAsync($"/api/v1/submissions/{submissionId}/reviews",
            new CreateReviewRequest(60, null, ReviewDecision.Reject));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<(HttpClient Company, HttpClient Candidate, Guid SubmissionId)> SetupSubmissionAsync()
    {
        var company = await CompanyClientAsync();

        var createChallenge = await company.PostAsJsonAsync("/api/v1/challenges",
            new CreateChallengeRequest($"Zadanie {Guid.NewGuid():N}", "Opis.", ChallengeDifficulty.Mid, null));
        var challenge = await createChallenge.Content.ReadFromJsonAsync<ChallengeResponse>();
        (await company.PostAsync($"/api/v1/challenges/{challenge!.Id}/publish", content: null)).EnsureSuccessStatusCode();

        var candidate = await CandidateClientAsync();
        var submit = await candidate.PostAsJsonAsync($"/api/v1/challenges/{challenge.Id}/submissions",
            new CreateSubmissionRequest("https://github.com/me/repo", null));
        var submission = await submit.Content.ReadFromJsonAsync<SubmissionResponse>();

        return (company, candidate, submission!.Id);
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
