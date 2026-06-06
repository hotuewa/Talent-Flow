using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TalentFlow.IntegrationTests;

/// <summary>
/// Smoke test: cała aplikacja (DI Application + Infrastructure) bootuje się i odpowiada na liveness.
/// AddInfrastructure wymaga connection stringa (fail-fast), więc test dostarcza atrapę —
/// endpoint /health (liveness) nie odpytuje bazy, więc realny SQL Server nie jest potrzebny.
/// Testy wymagające bazy (Testcontainers) dochodzą od Stage 7.3.
/// </summary>
public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", "Server=localhost;Database=TalentFlow_Test;TrustServerCertificate=True");
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz");
        });
    }

    [Fact]
    public async Task Get_health_liveness_returns_200_ok()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
