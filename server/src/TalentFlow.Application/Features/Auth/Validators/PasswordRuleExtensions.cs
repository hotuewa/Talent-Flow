using FluentValidation;

namespace TalentFlow.Application.Features.Auth.Validators;

public static class PasswordRuleExtensions
{
    /// <summary>Polityka haseł (Stage 6): min 12, max 128, mała+wielka litera+cyfra.</summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Hasło jest wymagane.")
            .MinimumLength(12).WithMessage("Hasło musi mieć co najmniej 12 znaków.")
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Hasło musi zawierać wielką literę.")
            .Matches("[a-z]").WithMessage("Hasło musi zawierać małą literę.")
            .Matches("[0-9]").WithMessage("Hasło musi zawierać cyfrę.");
}
