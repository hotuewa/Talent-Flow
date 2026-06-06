using System.Threading.RateLimiting;

namespace TalentFlow.Api.Extensions;

public static class RateLimitingExtensions
{
    /// <summary>Polityka dla endpointów uwierzytelniania (ostrzejszy limit niż globalny).</summary>
    public const string AuthPolicy = "auth";

    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var globalPermit = configuration.GetValue("RateLimiting:PermitLimit", 100);
        var authPermit = configuration.GetValue("RateLimiting:AuthPermitLimit", 10);
        var window = TimeSpan.FromMinutes(1);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Globalny limit — partycjonowany po IP klienta (za Azure: realne IP z X-Forwarded-For).
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = globalPermit, Window = window }));

            // Ostrzejszy limit na endpointach auth (login/rejestracja/reset).
            options.AddPolicy(AuthPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = authPermit, Window = window }));
        });

        return services;
    }

    private static string ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
