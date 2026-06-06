using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Candidates.Dtos;
using TalentFlow.Application.Features.Skills.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Identity;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Candidates;

[Collection("Integration")]
public class CandidatesApiTests
{
    private readonly TalentFlowApiFactory _factory;

    public CandidatesApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Candidate_updates_profile_returns_200()
    {
        var (client, _) = await CandidateClientAsync();

        var response = await client.PutAsJsonAsync("/api/v1/candidates/me",
            new UpdateCandidateProfileRequest("Senior .NET dev", "Bio", "Warszawa", 5, true, ProfileVisibility.Public));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CandidateProfileResponse>();
        Assert.Equal("Senior .NET dev", body!.Headline);
        Assert.Equal(5, body.YearsOfExperience);
    }

    [Fact]
    public async Task Candidate_sets_skills_and_they_appear_in_profile()
    {
        var skillId = await CreateSkillAsync($"Skill-{Guid.NewGuid():N}");
        var (client, _) = await CandidateClientAsync();

        var set = await client.PutAsJsonAsync("/api/v1/candidates/me/skills",
            new SetCandidateSkillsRequest(new[] { new CandidateSkillInput(skillId, SkillLevel.Advanced) }));
        Assert.Equal(HttpStatusCode.NoContent, set.StatusCode);

        var profile = await client.GetFromJsonAsync<CandidateProfileResponse>("/api/v1/candidates/me");
        Assert.Contains(profile!.Skills, s => s.SkillId == skillId && s.Level == "Advanced");
    }

    [Fact]
    public async Task Private_profile_hidden_from_others_404()
    {
        var (candidate, candidateUserId) = await CandidateClientAsync();
        await candidate.PutAsJsonAsync("/api/v1/candidates/me",
            new UpdateCandidateProfileRequest("Tajny", null, null, 3, true, ProfileVisibility.Private));

        var (other, _) = await CandidateClientAsync();
        var response = await other.GetAsync($"/api/v1/candidates/{candidateUserId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Company_search_returns_public_open_candidate()
    {
        var (candidate, candidateUserId) = await CandidateClientAsync();
        await candidate.PutAsJsonAsync("/api/v1/candidates/me",
            new UpdateCandidateProfileRequest("Otwarty na pracę", null, "Kraków", 2, true, ProfileVisibility.Public));

        var company = await CompanyClientAsync();
        var result = await company.GetFromJsonAsync<Paginated<CandidateListItemResponse>>(
            "/api/v1/candidates?openToWork=true&pageSize=100");

        Assert.Contains(result!.Items, c => c.UserId == candidateUserId);
    }

    // ── Helpers ──────────────────────────────────────────────────────────
    private async Task<Guid> CreateSkillAsync(string name)
    {
        var admin = await AdminClientAsync();
        var response = await admin.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest(name));
        response.EnsureSuccessStatusCode();
        var skill = await response.Content.ReadFromJsonAsync<SkillResponse>();
        return skill!.Id;
    }

    private async Task<(HttpClient Client, Guid UserId)> CandidateClientAsync()
    {
        var email = $"candidate_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCandidateRequest(email, "Sup3rTajneHaslo!", "Jan", "Kowalski",
            new DateOnly(2000, 1, 1), Consents());
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/candidate", register)).EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Sup3rTajneHaslo!"));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return (client, body.User.Id);
    }

    private async Task<HttpClient> CompanyClientAsync()
    {
        var email = $"company_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCompanyRequest(email, "Sup3rTajneHaslo!", "Anna", "Nowak",
            new DateOnly(1990, 1, 1), Consents(), $"Firma {Guid.NewGuid():N}");
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/company", register)).EnsureSuccessStatusCode();
        return await AuthenticateAsync(client, email);
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var email = $"admin_{Guid.NewGuid():N}@test.local";
        const string password = "Sup3rTajneHaslo!";
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = email, Email = email, FirstName = "Admin", LastName = "User",
                DateOfBirth = new DateOnly(1990, 1, 1), CreatedAt = DateTime.UtcNow
            };
            Assert.True((await userManager.CreateAsync(user, password)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(user, Roles.Admin)).Succeeded);
        }
        return await AuthenticateAsync(_factory.CreateClient(), email);
    }

    private static async Task<HttpClient> AuthenticateAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Sup3rTajneHaslo!"));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }
}
