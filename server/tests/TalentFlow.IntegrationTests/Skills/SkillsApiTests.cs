using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Skills.Dtos;
using TalentFlow.Infrastructure.Identity;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Skills;

/// <summary>
/// Przekrój HTTP → autoryzacja → walidacja → serwis → repozytorium → realny SQL Server.
/// GET wymaga zalogowania; POST tylko roli Admin.
/// </summary>
[Collection("Integration")]
public class SkillsApiTests
{
    private readonly TalentFlowApiFactory _factory;

    public SkillsApiTests(TalentFlowApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Post_as_admin_creates_skill_201_with_slug()
    {
        var client = await AuthenticatedClientAsync(Roles.Admin);

        var response = await client.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest("React"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var skill = await response.Content.ReadFromJsonAsync<SkillResponse>();
        Assert.NotNull(skill);
        Assert.Equal("React", skill!.Name);
        Assert.Equal("react", skill.Slug);
    }

    [Fact]
    public async Task Post_duplicate_name_returns_409()
    {
        var client = await AuthenticatedClientAsync(Roles.Admin);
        await client.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest("TypeScript"));

        var second = await client.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest("TypeScript"));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Post_as_non_admin_returns_403()
    {
        var client = await AuthenticatedClientAsync(Roles.Candidate);

        var response = await client.PostAsJsonAsync("/api/v1/skills",
            new CreateSkillRequest($"Vue-{Guid.NewGuid():N}"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_without_authentication_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest("Docker"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_search_returns_matching_skills_for_authenticated_user()
    {
        var admin = await AuthenticatedClientAsync(Roles.Admin);
        await admin.PostAsJsonAsync("/api/v1/skills", new CreateSkillRequest("Kubernetes"));

        var candidate = await AuthenticatedClientAsync(Roles.Candidate);
        var response = await candidate.GetAsync("/api/v1/skills?search=kube");

        response.EnsureSuccessStatusCode();
        var skills = await response.Content.ReadFromJsonAsync<List<SkillResponse>>();
        Assert.NotNull(skills);
        Assert.Contains(skills!, s => s.Name == "Kubernetes");
    }

    [Fact]
    public async Task Get_search_without_authentication_returns_401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/skills?search=x");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>Tworzy użytkownika z zadaną rolą (przez UserManager) i zwraca klienta z Bearer tokenem.</summary>
    private async Task<HttpClient> AuthenticatedClientAsync(string role)
    {
        var email = $"{role.ToLowerInvariant()}_{Guid.NewGuid():N}@test.local";
        const string password = "Sup3rTajneHaslo!";

        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FirstName = "Test",
                LastName = "User",
                DateOfBirth = new DateOnly(2000, 1, 1),
                CreatedAt = DateTime.UtcNow
            };
            Assert.True((await userManager.CreateAsync(user, password)).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(user, role)).Succeeded);
        }

        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        return client;
    }
}
