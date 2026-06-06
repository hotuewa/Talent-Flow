using FluentValidation;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;

namespace TalentFlow.Application.Features.Auth.Validators;

public sealed class RegisterCompanyRequestValidator : RegistrationRequestValidator<RegisterCompanyRequest>
{
    public RegisterCompanyRequestValidator(IDateTimeProvider clock) : base(clock)
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Nazwa firmy jest wymagana.")
            .MaximumLength(200);
    }
}
