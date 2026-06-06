using FluentValidation;
using TalentFlow.Application.Features.Submissions.Dtos;

namespace TalentFlow.Application.Features.Submissions.Validators;

public sealed class CreateSubmissionRequestValidator : AbstractValidator<CreateSubmissionRequest>
{
    public CreateSubmissionRequestValidator()
    {
        RuleFor(x => x.SolutionUrl)
            .NotEmpty().WithMessage("Link do rozwiązania jest wymagany.")
            .MaximumLength(2048)
            .Must(BeValidHttpUrl).WithMessage("Link musi być poprawnym adresem http(s).");

        RuleFor(x => x.Notes).MaximumLength(5000);
    }

    private static bool BeValidHttpUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
