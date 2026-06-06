using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Application.Features.Candidates;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Reviews;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Application.Features.Submissions;

namespace TalentFlow.Application;

/// <summary>
/// Composition root warstwy aplikacji: use-case'y / serwisy i walidatory FluentValidation.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<IChallengeService, ChallengeService>();
        services.AddScoped<ISubmissionService, SubmissionService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<ICandidateService, CandidateService>();
        services.AddScoped<IBillingService, BillingService>();

        return services;
    }
}
