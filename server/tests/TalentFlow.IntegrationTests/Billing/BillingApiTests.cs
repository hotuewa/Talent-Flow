using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Billing.Dtos;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Persistence;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Billing;

[Collection("Integration")]
public class BillingApiTests
{
    private const string Password = "Sup3rTajneHaslo!";

    private readonly TalentFlowApiFactory _factory;

    public BillingApiTests(TalentFlowApiFactory factory) => _factory = factory;

    private static IReadOnlyList<ConsentInput> Consents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    [Fact]
    public async Task Plans_are_publicly_listed()
    {
        var anonymous = _factory.CreateClient();

        var plans = await anonymous.GetFromJsonAsync<List<PlanResponse>>("/api/v1/billing/plans");

        Assert.Contains(plans!, p => p.Plan == "Pro");
        Assert.Contains(plans!, p => p.Plan == "Free");
    }

    [Fact]
    public async Task Company_subscription_defaults_to_free()
    {
        var (client, _) = await CompanyClientAsync();

        var subscription = await client.GetFromJsonAsync<SubscriptionResponse>("/api/v1/billing/subscription");

        Assert.Equal("Free", subscription!.Plan);
        Assert.Equal("None", subscription.Status);
    }

    [Fact]
    public async Task Checkout_session_when_stripe_disabled_returns_503()
    {
        var (client, _) = await CompanyClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/billing/checkout-session",
            new CreateCheckoutSessionRequest(SubscriptionPlan.Pro, "https://app/success", "https://app/cancel"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Pro_subscription_raises_publish_limit_above_free()
    {
        var (client, companyId) = await CompanyClientAsync();
        await SeedActiveSubscriptionAsync(companyId, SubscriptionPlan.Pro);

        var first = await CreateAsync(client, $"A {Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/challenges/{first}/publish", content: null)).StatusCode);

        var second = await CreateAsync(client, $"B {Guid.NewGuid():N}");
        // Na Free byłoby 403 — na Pro limit jest wyższy.
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/challenges/{second}/publish", content: null)).StatusCode);
    }

    private async Task SeedActiveSubscriptionAsync(Guid companyId, SubscriptionPlan plan)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var subscription = new Subscription(companyId, DateTime.UtcNow);
        subscription.Apply(plan, SubscriptionStatus.Active, "sub_test", null, DateTime.UtcNow);
        db.Subscriptions.Add(subscription);
        await db.SaveChangesAsync();
    }

    private static async Task<Guid> CreateAsync(HttpClient company, string title)
    {
        var response = await company.PostAsJsonAsync("/api/v1/challenges",
            new CreateChallengeRequest(title, "Opis.", ChallengeDifficulty.Mid, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ChallengeResponse>())!.Id;
    }

    private async Task<(HttpClient Client, Guid CompanyId)> CompanyClientAsync()
    {
        var email = $"billing_{Guid.NewGuid():N}@test.local";
        var register = new RegisterCompanyRequest(email, Password, "Anna", "Nowak",
            new DateOnly(1990, 1, 1), Consents(), $"Firma {Guid.NewGuid():N}");
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/auth/register/company", register)).EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password));
        var body = (await login.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);

        return (client, body.User.CompanyId!.Value);
    }
}
