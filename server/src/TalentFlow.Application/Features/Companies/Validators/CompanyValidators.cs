using FluentValidation;
using TalentFlow.Application.Features.Companies.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Companies.Validators;

public sealed class UpdateCompanyRequestValidator : AbstractValidator<UpdateCompanyRequest>
{
    public UpdateCompanyRequestValidator()
    {
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.WebsiteUrl).MaximumLength(500)
            .Must(BeValidHttpUrlOrEmpty).WithMessage("Adres WWW musi być poprawnym http(s).");
    }

    private static bool BeValidHttpUrlOrEmpty(string? url) =>
        string.IsNullOrWhiteSpace(url) ||
        (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));
}

public sealed class InviteRecruiterRequestValidator : AbstractValidator<InviteRecruiterRequest>
{
    public InviteRecruiterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Role)
            .Must(r => r is CompanyRole.Admin or CompanyRole.Recruiter)
            .WithMessage("Zaprosić można wyłącznie jako Admin lub Recruiter.");
    }
}

public sealed class AcceptInvitationRequestValidator : AbstractValidator<AcceptInvitationRequest>
{
    public AcceptInvitationRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
    }
}
