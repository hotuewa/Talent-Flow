using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;

namespace TalentFlow.Application.Features.Auth.Validators;

public sealed class RegisterCandidateRequestValidator : RegistrationRequestValidator<RegisterCandidateRequest>
{
    public RegisterCandidateRequestValidator(IDateTimeProvider clock) : base(clock)
    {
    }
}
