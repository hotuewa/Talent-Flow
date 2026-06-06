using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Companies.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Companies;

[Collection("Integration")]
public class CompanyManagementApiTests
{
    private const string Password = "Sup3rTajneHaslo!";

    private readonly TalentFlowApiFactory _factory;

    public CompanyManagementApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Owner_updates_company_profile()
    {
        var (client, _) = await CompanyClientAsync();

        var response = await client.PatchAsJsonAsync("/api/v1/companies/me",
            new UpdateCompanyRequest("Najlepsza firma IT", "https://acme.example"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CompanyResponse>();
        Assert.Equal("Najlepsza firma IT", body!.Description);
        Assert.Equal("https://acme.example", body.WebsiteUrl);
    }

    [Fact]
    public async Task Public_company_profile_is_accessible_anonymously()
    {
        var (_, companyId) = await CompanyClientAsync();

        var anonymous = _factory.CreateClient(); // bez tokenu
        var response = await anonymous.GetAsync($"/api/v1/companies/{companyId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Members_list_contains_owner()
    {
        var (client, _) = await CompanyClientAsync();

        var members = await client.GetFromJsonAsync<List<CompanyMemberResponse>>("/api/v1/companies/me/members");

        Assert.Contains(members!, m => m.Role == "Owner");
    }

    [Fact]
    public async Task Invite_and_accept_adds_recruiter_to_company()
    {
        var (owner, _) = await CompanyClientAsync();
        var (recruiter, recruiterEmail, recruiterUserId) = await CandidateClientAsync();

        var invite = await owner.PostAsJsonAsync("/api/v1/companies/me/invitations",
            new InviteRecruiterRequest(recruiterEmail, CompanyRole.Recruiter));
        invite.EnsureSuccessStatusCode();

        var captured = _factory.Services.GetRequiredService<CapturingEmailSender>().LastTo(recruiterEmail);
        Assert.NotNull(captured);
        var token = ExtractToken(captured!.Body);

        var accept = await recruiter.PostAsJsonAsync("/api/v1/invitations/accept", new AcceptInvitationRequest(token));
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var members = await owner.GetFromJsonAsync<List<CompanyMemberResponse>>("/api/v1/companies/me/members");
        Assert.Contains(members!, m => m.UserId == recruiterUserId && m.Role == "Recruiter");
    }

    private static string ExtractToken(string body)
    {
        const string marker = "token=";
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = body.IndexOf('"', start);
        return body[start..end];
    }

    private async Task<(HttpClient Client, Guid CompanyId)> CompanyClientAsync()
    {
        var email = $"company_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCompanyRequest(email, Password, "Anna", "Nowak",
            new DateOnly(1990, 1, 1), Consents(), $"Firma {Guid.NewGuid():N}");
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/company", register)).EnsureSuccessStatusCode();

        var body = await AuthenticateAsync(client, email);
        return (client, body.User.CompanyId!.Value);
    }

    private async Task<(HttpClient Client, string Email, Guid UserId)> CandidateClientAsync()
    {
        var email = $"recruiter_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCandidateRequest(email, Password, "Jan", "Kowalski",
            new DateOnly(2000, 1, 1), Consents());
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/candidate", register)).EnsureSuccessStatusCode();

        var body = await AuthenticateAsync(client, email);
        return (client, email, body.User.Id);
    }

    private static async Task<LoginResponse> AuthenticateAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password));
        var body = (await login.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return body;
    }
}
