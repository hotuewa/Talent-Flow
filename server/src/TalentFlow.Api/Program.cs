using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using Serilog.Events;
using TalentFlow.Api.Extensions;
using TalentFlow.Api.Filters;
using TalentFlow.Api.Middleware;
using TalentFlow.Api.Security;
using TalentFlow.Application;
using TalentFlow.Application.Common;
using TalentFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Serilog — logi strukturalne. NIE logujemy ciał żądań ani nagłówków (sekrety nie trafiają do logów).
builder.Logging.ClearProviders();
builder.Services.AddSerilog(lc => lc
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console());

// ── Rejestracja usług ────────────────────────────────────────────────
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    // Enumy w JSON jako stringi (np. "Junior", "Published") w żądaniach i odpowiedziach.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// CORS — origins z konfiguracji (Stage 6). AllowCredentials wymagane przez cookie refresh.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// Warstwy domenowe — na razie zaślepki, wypełniane od Stage 7.2.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

// DataProtection — wymagane przez providery tokenów Identity (reset hasła / potwierdzenie e-maila).
// TODO(Stage 9): trwałe przechowywanie kluczy (Key Vault / blob) dla wielu instancji.
builder.Services.AddDataProtection();
builder.Services.AddAppRateLimiting(builder.Configuration);

var app = builder.Build();

// ── Potok HTTP ───────────────────────────────────────────────────────
// Realne IP klienta zza proxy (Azure) — potrzebne do rate limitingu.
// TODO(Stage 9): skonfiguruj zaufane proxy/sieci (KnownProxies/KnownNetworks).
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Globalna obsługa wyjątków → RFC 9457 ProblemDetails.
app.UseExceptionHandler();

// Logowanie żądań (metoda/ścieżka/status/czas) — bez ciał i nagłówków.
app.UseSerilogRequestLogging();

// Nagłówki bezpieczeństwa na każdej odpowiedzi.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

if (!app.Environment.IsDevelopment())
    app.UseHsts();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "TalentFlow API v1"));
}

app.UseHttpsRedirection();
app.UseCors("Frontend");

if (app.Configuration.GetValue("RateLimiting:Enabled", true))
    app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Liveness: proces żyje (bez odpytywania zależności) — dla orchestratora / load balancera.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
// Readiness: gotowość do ruchu — pinguje bazę (check z tagiem "ready").
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// TODO(Stage 7.x): legacy shim dla client/useServerStatus —
// usunąć po przełączeniu klienta na GET /health.
app.MapGet("/api/test", () => Results.Ok(true));

// Migracje na starcie — tylko gdy Database:MigrateOnStartup=true (np. docker-compose).
app.ApplyMigrations();

app.Run();

// Udostępnia typ Program dla WebApplicationFactory<Program> w testach integracyjnych.
public partial class Program;
