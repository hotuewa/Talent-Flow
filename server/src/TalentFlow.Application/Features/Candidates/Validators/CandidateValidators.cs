using FluentValidation;
using TalentFlow.Application.Features.Candidates.Dtos;

namespace TalentFlow.Application.Features.Candidates.Validators;

public sealed class UpdateCandidateProfileRequestValidator : AbstractValidator<UpdateCandidateProfileRequest>
{
    public UpdateCandidateProfileRequestValidator()
    {
        RuleFor(x => x.Headline).MaximumLength(200);
        RuleFor(x => x.Bio).MaximumLength(5000);
        RuleFor(x => x.LocationCity).MaximumLength(100);
        RuleFor(x => x.YearsOfExperience).InclusiveBetween(0, 70);
        RuleFor(x => x.Visibility).IsInEnum();
    }
}

public sealed class SetCandidateSkillsRequestValidator : AbstractValidator<SetCandidateSkillsRequest>
{
    public SetCandidateSkillsRequestValidator()
    {
        RuleFor(x => x.Skills).NotNull();
        RuleFor(x => x.Skills).Must(s => s == null || s.Count <= 50)
            .WithMessage("Maksymalnie 50 umiejętności.");
        RuleFor(x => x.Skills).Must(NoDuplicates)
            .WithMessage("Umiejętności nie mogą się powtarzać.");
        RuleForEach(x => x.Skills).ChildRules(skill =>
        {
            skill.RuleFor(s => s.SkillId).NotEmpty();
            skill.RuleFor(s => s.Level).IsInEnum();
        });
    }

    private static bool NoDuplicates(IReadOnlyList<CandidateSkillInput>? skills) =>
        skills is null || skills.Select(s => s.SkillId).Distinct().Count() == skills.Count;
}
