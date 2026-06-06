using FluentValidation;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Auth.Validators;

/// <summary>Wspólne reguły rejestracji: e-mail, hasło, dane osobowe, wiek ≥16, wymagane zgody RODO.</summary>
public abstract class RegistrationRequestValidator<T> : AbstractValidator<T>
    where T : IRegistrationRequest
{
    private const int MinAge = 16;

    protected RegistrationRequestValidator(IDateTimeProvider clock)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-mail jest wymagany.")
            .EmailAddress().WithMessage("Nieprawidłowy format e-maila.")
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Hasło jest wymagane.")
            .MinimumLength(12).WithMessage("Hasło musi mieć co najmniej 12 znaków.")
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Hasło musi zawierać wielką literę.")
            .Matches("[a-z]").WithMessage("Hasło musi zawierać małą literę.")
            .Matches("[0-9]").WithMessage("Hasło musi zawierać cyfrę.");

        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);

        RuleFor(x => x.DateOfBirth)
            .Must(dob => IsAtLeast(dob, clock, MinAge))
            .WithMessage($"Wymagany minimalny wiek to {MinAge} lat.");

        RuleFor(x => x.Consents)
            .Must(HasRequiredConsents)
            .WithMessage("Wymagana zgoda na Politykę prywatności i Regulamin.");
    }

    private static bool IsAtLeast(DateOnly dateOfBirth, IDateTimeProvider clock, int minAge)
    {
        if (dateOfBirth == default)
            return false;

        var today = DateOnly.FromDateTime(clock.UtcNow);
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age))
            age--;

        return age >= minAge;
    }

    private static bool HasRequiredConsents(IReadOnlyList<ConsentInput>? consents) =>
        consents is not null
        && consents.Any(c => c.Type == ConsentType.Privacy && c.Granted)
        && consents.Any(c => c.Type == ConsentType.TermsOfService && c.Granted);
}
