using FluentValidation;
using TalentFlow.Application.Features.Challenges.Dtos;

namespace TalentFlow.Application.Features.Challenges.Validators;

public sealed class UpdateChallengeRequestValidator : AbstractValidator<UpdateChallengeRequest>
{
    public UpdateChallengeRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(3).MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(10_000);
        RuleFor(x => x.Difficulty).IsInEnum();
        When(x => x.Deadline.HasValue, () =>
            RuleFor(x => x.Deadline!.Value).GreaterThan(DateTime.UtcNow).WithMessage("Termin musi być w przyszłości."));
    }
}
