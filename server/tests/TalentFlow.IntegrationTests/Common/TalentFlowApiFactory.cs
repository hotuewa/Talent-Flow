using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Common;
using TalentFlow.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace TalentFlow.IntegrationTests.Common;

/// <summary>
/// Współdzielona fabryka hosta testowego: realny SQL Server w kontenerze + zaaplikowane migracje.
/// HIBP wyłączone (Security:EnablePwnedPasswordCheck=false), by testy nie wołały zewnętrznego API.
/// </summary>
public sealed class TalentFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _database =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Security:EnablePwnedPasswordCheck", "false");
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz");
        builder.UseSetting("RateLimiting:Enabled", "false"); // masowe logowania w testach nie wpadają w limit

        // Przechwytywanie e-maili (do odczytania tokenu zaproszenia z linku).
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<CapturingEmailSender>();
            services.AddScoped<IEmailSender>(sp => sp.GetRequiredService<CapturingEmailSender>());
        });
    }

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }
}
