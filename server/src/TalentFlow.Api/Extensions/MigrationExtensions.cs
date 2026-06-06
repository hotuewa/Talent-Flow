using Microsoft.EntityFrameworkCore;
using TalentFlow.Infrastructure.Persistence;

namespace TalentFlow.Api.Extensions;

public static class MigrationExtensions
{
    /// <summary>
    /// Aplikuje migracje na starcie — TYLKO gdy Database:MigrateOnStartup=true (np. docker-compose).
    /// W produkcji wielo-instancyjnej preferowany osobny krok migracji w pipeline (patrz DEPLOYMENT.md).
    /// </summary>
    public static void ApplyMigrations(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Database:MigrateOnStartup", false))
            return;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
    }
}
