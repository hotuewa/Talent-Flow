using FluentValidation;
using TalentFlow.Application.Features.Account.Dtos;

namespace TalentFlow.Application.Features.Account.Validators;

public sealed class DeleteAccountRequestValidator : AbstractValidator<DeleteAccountRequest>
{
    public DeleteAccountRequestValidator()
    {
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class UpdateConsentRequestValidator : AbstractValidator<UpdateConsentRequest>
{
    public UpdateConsentRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
    }
}
