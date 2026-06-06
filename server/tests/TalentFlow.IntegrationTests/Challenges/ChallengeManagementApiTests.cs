using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Application.Features.Skills.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Identity;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Challenges;

[Collection("Integration")]
public class ChallengeManagementApiTests
{
    private const string Password = "Sup3rTajneHaslo!";

    private readonly TalentFlowApiFactory _factory;

    public ChallengeManagementApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Create_with_skills_includes_them_in_response()
    {
        var skillId = await CreateSkillAsync($"Skill-{Guid.NewGuid():N}");
        var company = await CompanyClientAsync();

        var response = await company.PostAsJsonAsync("/api/v1/challenges",
            new CreateChallengeRequest($"Zadanie {Guid.NewGuid():N}", "Opis.", ChallengeDifficulty.Mid, null, new[] { skillId }));

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ChallengeResponse>();
        Assert.Contains(body!.Skills, s => s.SkillId == skillId);
    }

    [Fact]
    public async Task Update_changes_title()
    {
        var company = await CompanyClientAsync();
        var id = await CreateChallengeAsync(company);

        var update = await company.PutAsJsonAsync($"/api/v1/challenges/{id}",
            new UpdateChallengeRequest("Zmieniony tytuł", "Nowy opis.", ChallengeDifficulty.Senior, null, null));

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var body = await update.Content.ReadFromJsonAsync<ChallengeResponse>();
        Assert.Equal("Zmieniony tytuł", body!.Title);
        Assert.Equal("Senior", body.Difficulty);
    }

    [Fact]
    public async Task Delete_draft_hard_removes_it()
    {
        var company = await CompanyClientAsync();
        var id = await CreateChallengeAsync(company);

        var delete = await company.DeleteAsync($"/api/v1/challenges/{id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await company.GetAsync($"/api/v1/challenges/{id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Delete_published_archives_it()
    {
        var company = await CompanyClientAsync();
        var id = await CreateChallengeAsync(company);
        (await company.PostAsync($"/api/v1/challenges/{id}/publish", content: null)).EnsureSuccessStatusCode();

        var delete = await company.DeleteAsync($"/api/v1/challenges/{id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        // Właściciel nadal widzi zadanie — w stanie Archived.
        var body = await company.GetFromJsonAsync<ChallengeResponse>($"/api/v1/challenges/{id}");
        Assert.Equal("Archived", body!.Status);
    }

    private static async Task<Guid> CreateChallengeAsync(HttpClient company)
    {
        var response = await company.PostAsJsonAsync("/api/v1/challenges",
            new CreateChallengeRequest($"Zadanie {Guid.NewGuid():N}", "Opis.", ChallengeDifficulty.Mid, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ChallengeResponse>())!.Id;
    }

    private async Task<Guid> CreateSkillAsync(string name)
    {
        var admin = await AdminClientAsync();
        var response = await admin.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SkillResponse>())!.Id;
    }

    private async Task<HttpClient> CompanyClientAsync()
    {
        var email = $"company_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCompanyRequest(email, Password, "Anna", "Nowak",
            new DateOnly(1990, 1, 1), Consents(), $"Firma {Guid.NewGuid():N}");
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/company", register)).EnsureSuccessStatusCode();
        return await AuthenticateAsync(client, email);
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var email = $"admin_{Guid.NewGuid():N}@test.local";
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = email, Email = email, FirstName = "Admin", LastName = "User",
                DateOfBirth = new DateOnly(1990, 1, 1), CreatedAt = DateTime.UtcNow
            };
            Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(user, Roles.Admin)).Succeeded);
        }
        return await AuthenticateAsync(_factory.CreateClient(), email);
    }

    private static async Task<HttpClient> AuthenticateAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }
}
