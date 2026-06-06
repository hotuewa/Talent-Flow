using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Persistence;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Auth;

[Collection("Integration")]
public class AuthApiTests
{
    private readonly TalentFlowApiFactory _factory;
    private readonly HttpClient _client;

    public AuthApiTests(TalentFlowApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static IReadOnlyList<ConsentInput> RequiredConsents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Register_candidate_returns_201()
    {
        var request = new RegisterCandidateRequest(
            $"cand_{Guid.NewGuid():N}@test.local", "Sup3rTajneHaslo!", "Jan", "Kowalski",
            new DateOnly(2000, 1, 1), RequiredConsents());

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisteredUserResponse>();
        Assert.NotNull(body);
        Assert.Equal(request.Email, body!.Email);
    }

    [Fact]
    public async Task Register_candidate_duplicate_email_returns_409()
    {
        var email = $"dup_{Guid.NewGuid():N}@test.local";
        var request = new RegisterCandidateRequest(email, "Sup3rTajneHaslo!", "Jan", "Kowalski",
            new DateOnly(2000, 1, 1), RequiredConsents());

        await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request);
        var second = await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_candidate_underage_returns_400()
    {
        var request = new RegisterCandidateRequest($"minor_{Guid.NewGuid():N}@test.local",
            "Sup3rTajneHaslo!", "Maly", "Geniusz", new DateOnly(2015, 1, 1), RequiredConsents());

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_candidate_missing_terms_consent_returns_400()
    {
        var request = new RegisterCandidateRequest($"noconsent_{Guid.NewGuid():N}@test.local",
            "Sup3rTajneHaslo!", "Jan", "Kowalski", new DateOnly(2000, 1, 1),
            new[] { new ConsentInput(ConsentType.Privacy, true) }); // brak zgody na Regulamin

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_company_creates_company_and_owner_membership()
    {
        var email = $"comp_{Guid.NewGuid():N}@test.local";
        var companyName = $"Acme {Guid.NewGuid():N}";
        var request = new RegisterCompanyRequest(email, "Sup3rTajneHaslo!", "Anna", "Nowak",
            new DateOnly(1990, 5, 5), RequiredConsents(), companyName);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register/company", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisteredUserResponse>();
        Assert.NotNull(body);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var company = await db.Companies.FirstOrDefaultAsync(c => c.Name == companyName);
        Assert.NotNull(company);

        var membership = await db.CompanyMemberships
            .FirstOrDefaultAsync(m => m.CompanyId == company!.Id && m.UserId == body!.Id);
        Assert.NotNull(membership);
        Assert.Equal(CompanyRole.Owner, membership!.Role);
    }

    [Fact]
    public async Task Login_returns_token_and_sets_refresh_cookie()
    {
        var (email, password) = await RegisterCandidateAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.Equal("Bearer", body.TokenType);
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies!, c => c.StartsWith("refreshToken="));
    }

    [Fact]
    public async Task Authenticated_me_returns_current_user()
    {
        var (email, password) = await RegisterCandidateAsync();
        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        var me = await _client.GetFromJsonAsync<MeResponse>("/api/v1/auth/me");

        Assert.NotNull(me);
        Assert.Equal(email, me!.Email);
        Assert.Contains("Candidate", me.Roles);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var (email, _) = await RegisterCandidateAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "ZleHaslo123!!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_with_valid_cookie_rotates_and_returns_new_access_token()
    {
        var client = CreateSecureClient(handleCookies: true);
        var (email, password) = await RegisterCandidateAsync(client);
        (await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password))).EnsureSuccessStatusCode();

        var refresh = await client.PostAsync("/api/v1/auth/refresh", content: null);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var body = await refresh.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
    }

    [Fact]
    public async Task Refresh_without_cookie_returns_401()
    {
        var client = CreateSecureClient(handleCookies: false);

        var response = await client.PostAsync("/api/v1/auth/refresh", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Reused_refresh_token_returns_401_and_invalidates_session()
    {
        var client = CreateSecureClient(handleCookies: false);
        var (email, password) = await RegisterCandidateAsync(client);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        var oldCookie = ExtractRefreshCookie(login);

        // Pierwsze użycie — rotacja (stary token zostaje unieważniony).
        (await SendWithCookie(client, "/api/v1/auth/refresh", oldCookie)).EnsureSuccessStatusCode();

        // Ponowne użycie TEGO SAMEGO (już unieważnionego) tokenu → wykrycie reuse → 401.
        var reuse = await SendWithCookie(client, "/api/v1/auth/refresh", oldCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        var client = CreateSecureClient(handleCookies: false);
        var (email, password) = await RegisterCandidateAsync(client);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        var cookie = ExtractRefreshCookie(login);

        var logout = await SendWithCookie(client, "/api/v1/auth/logout", cookie);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refreshAfterLogout = await SendWithCookie(client, "/api/v1/auth/refresh", cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
    }

    private HttpClient CreateSecureClient(bool handleCookies) =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = handleCookies
        });

    private static async Task<HttpResponseMessage> SendWithCookie(HttpClient client, string url, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", cookie);
        return await client.SendAsync(request);
    }

    private static string ExtractRefreshCookie(HttpResponseMessage response)
    {
        var setCookie = response.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("refreshToken="));
        return setCookie.Split(';')[0]; // "refreshToken=VALUE"
    }

    private Task<(string Email, string Password)> RegisterCandidateAsync() => RegisterCandidateAsync(_client);

    private static async Task<(string Email, string Password)> RegisterCandidateAsync(HttpClient client)
    {
        var email = $"login_{Guid.NewGuid():N}@test.local";
        const string password = "Sup3rTajneHaslo!";

        var request = new RegisterCandidateRequest(email, password, "Jan", "Kowalski",
            new DateOnly(2000, 1, 1), RequiredConsents());

        var response = await client.PostAsJsonAsync("/api/v1/auth/register/candidate", request);
        response.EnsureSuccessStatusCode();

        return (email, password);
    }
}
