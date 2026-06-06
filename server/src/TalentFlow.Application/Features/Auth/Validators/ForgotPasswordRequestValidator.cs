using FluentValidation;
using TalentFlow.Application.Features.Auth.Dtos;

namespace TalentFlow.Application.Features.Auth.Validators;

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}
