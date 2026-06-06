using FluentValidation;
using TalentFlow.Application.Features.Reviews.Dtos;

namespace TalentFlow.Application.Features.Reviews.Validators;

public sealed class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(x => x.Score).InclusiveBetween(0, 100);
        RuleFor(x => x.Decision).IsInEnum();
        RuleFor(x => x.Comment).MaximumLength(5000);
    }
}
