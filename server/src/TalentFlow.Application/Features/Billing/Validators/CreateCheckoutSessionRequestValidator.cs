using FluentValidation;
using TalentFlow.Application.Features.Billing.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Billing.Validators;

public sealed class CreateCheckoutSessionRequestValidator : AbstractValidator<CreateCheckoutSessionRequest>
{
    public CreateCheckoutSessionRequestValidator()
    {
        RuleFor(x => x.Plan)
            .IsInEnum()
            .NotEqual(SubscriptionPlan.Free).WithMessage("Plan Free nie wymaga płatności.");
        RuleFor(x => x.SuccessUrl).NotEmpty();
        RuleFor(x => x.CancelUrl).NotEmpty();
    }
}
