using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TalentFlow.IntegrationTests.CrossCutting;

/// <summary>
/// Testy warstwy przekrojowej (7.7). Własna fabryka z włączonym rate limitingiem i niskim limitem —
/// izolowana od współdzielonego kontenera (endpoint /health nie wymaga bazy).
/// </summary>
public class CrossCuttingTests : IClassFixture<CrossCuttingTests.HardenedFactory>
{
    public sealed class HardenedFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Default", "Server=localhost;Database=TalentFlow_Test;TrustServerCertificate=True");
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz");
            builder.UseSetting("RateLimiting:Enabled", "true");
            builder.UseSetting("RateLimiting:PermitLimit", "3"); // niski limit globalny do testu 429
        }
    }

    private readonly HardenedFactory _factory;

    public CrossCuttingTests(HardenedFactory factory) => _factory = factory;

    [Fact]
    public async Task Response_includes_security_headers()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.True(response.Headers.Contains("X-Content-Type-Options"));
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }

    [Fact]
    public async Task Exceeding_global_rate_limit_returns_429()
    {
        var client = _factory.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
            statuses.Add((await client.GetAsync("/health")).StatusCode);

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }
}
