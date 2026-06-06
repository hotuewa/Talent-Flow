using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Account;
using TalentFlow.Application.Features.Auth;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Application.Features.Candidates;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Companies;
using TalentFlow.Application.Features.Reviews;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Application.Features.Submissions;
using TalentFlow.Infrastructure.Email;
using TalentFlow.Infrastructure.Identity;
using TalentFlow.Infrastructure.Payments;
using TalentFlow.Infrastructure.Persistence;
using TalentFlow.Infrastructure.Persistence.Repositories;
using TalentFlow.Infrastructure.Time;

namespace TalentFlow.Infrastructure;

/// <summary>
/// Composition root warstwy infrastruktury: EF Core, Identity (Argon2id), repozytoria, Unit of Work.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Brak connection stringa 'ConnectionStrings:Default'. Ustaw go przez User Secrets (dev) " +
                "lub zmienną środowiskową / Azure Key Vault (prod). Wzór: server/.env.example.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddIdentityCore<AppUser>(options =>
        {
            // Polityka haseł (Stage 6): min 12, mała+wielka+cyfra; znak specjalny opcjonalny (NIST).
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = false;

            options.User.RequireUniqueEmail = true;

            // Logowanie dozwolone bez potwierdzenia e-maila; bramka przy publikacji/zgłoszeniu (późniejszy etap).
            options.SignIn.RequireConfirmedEmail = false;

            // Lockout: 5 nieudanych prób → blokada 15 min.
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddRoles<AppRole>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders(); // providery tokenów: reset hasła / potwierdzenie e-maila

        // Argon2id zamiast domyślnego PBKDF2 (rejestracja PO AddIdentityCore → nadpisuje domyślny hasher).
        services.AddScoped<IPasswordHasher<AppUser>, Argon2idPasswordHasher>();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ISkillRepository, SkillRepository>();
        services.AddScoped<IChallengeRepository, ChallengeRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<ICandidateProfileRepository, CandidateProfileRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ICompanyService, CompanyService>();

        var jwtOptions = new JwtOptions
        {
            Issuer = configuration["Jwt:Issuer"] ?? string.Empty,
            Audience = configuration["Jwt:Audience"] ?? string.Empty,
            SigningKey = configuration["Jwt:SigningKey"] ?? string.Empty,
            AccessTokenMinutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var accessMinutes) ? accessMinutes : 15,
            RefreshTokenDays = int.TryParse(configuration["Jwt:RefreshTokenDays"], out var refreshDays) ? refreshDays : 7
        };
        services.AddSingleton(jwtOptions);
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();

        services.AddSingleton(new AppOptions
        {
            FrontendBaseUrl = configuration["App:FrontendBaseUrl"] ?? "http://localhost:3000"
        });
        services.AddScoped<IEmailSender, LoggingEmailSender>();

        // HaveIBeenPwned screening hasła (k-anonimowość). Wyłączane w testach: Security:EnablePwnedPasswordCheck=false.
        var enablePwnedCheck = !string.Equals(
            configuration["Security:EnablePwnedPasswordCheck"], "false", StringComparison.OrdinalIgnoreCase);
        if (enablePwnedCheck)
        {
            services.AddHttpClient(PwnedPasswordValidator.HttpClientName, client =>
            {
                client.BaseAddress = new Uri("https://api.pwnedpasswords.com/");
                client.Timeout = TimeSpan.FromSeconds(5);
            });
            services.AddScoped<IPasswordValidator<AppUser>, PwnedPasswordValidator>();
        }

        // Płatności — Stripe gdy skonfigurowany (Stripe:SecretKey), inaczej bramka wyłączona (endpointy → 503).
        var stripeOptions = new StripeOptions
        {
            SecretKey = configuration["Stripe:SecretKey"] ?? string.Empty,
            WebhookSecret = configuration["Stripe:WebhookSecret"] ?? string.Empty,
            ProPriceId = configuration["Stripe:ProPriceId"] ?? string.Empty,
            EnterprisePriceId = configuration["Stripe:EnterprisePriceId"] ?? string.Empty
        };
        services.AddSingleton(stripeOptions);
        if (stripeOptions.IsConfigured)
            services.AddScoped<IPaymentGateway, StripePaymentGateway>();
        else
            services.AddScoped<IPaymentGateway, DisabledPaymentGateway>();

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>(name: "database", tags: new[] { "ready" });

        return services;
    }
}
