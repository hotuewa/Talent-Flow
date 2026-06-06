using FluentValidation;
using TalentFlow.Application.Features.Skills.Dtos;

namespace TalentFlow.Application.Features.Skills.Validators;

public sealed class CreateSkillRequestValidator : AbstractValidator<CreateSkillRequest>
{
    public CreateSkillRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Nazwa umiejętności jest wymagana.")
            .MinimumLength(2).WithMessage("Nazwa musi mieć co najmniej 2 znaki.")
            .MaximumLength(50).WithMessage("Nazwa może mieć maksymalnie 50 znaków.");
    }
}
