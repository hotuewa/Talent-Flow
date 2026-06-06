using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TalentFlow.Infrastructure.Persistence;

/// <summary>
/// Fabryka używana WYŁĄCZNIE przez `dotnet ef` w czasie projektowania (generowanie/aplikowanie migracji).
/// W runtime aplikacji DbContext rejestruje AddInfrastructure() — ta klasa nie jest wtedy używana.
/// Connection string czyta ze zmiennej ConnectionStrings__Default; przy jej braku stosuje lokalny dev-fallback
/// (do samego `migrations add` połączenie nie jest nawiązywane).
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Server=localhost,1433;Database=TalentFlow;User Id=sa;Password=Your_password123;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
