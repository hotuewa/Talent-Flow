using FluentValidation.TestHelper;
using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Application.Features.Auth.Validators;
using TalentFlow.Domain.Enums;

namespace TalentFlow.UnitTests.Auth;

public class RegisterCandidateRequestValidatorTests
{
    private readonly RegisterCandidateRequestValidator _validator;

    public RegisterCandidateRequestValidatorTests()
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(new DateTime(2026, 1, 1));
        _validator = new RegisterCandidateRequestValidator(clock);
    }

    private static IReadOnlyList<ConsentInput> RequiredConsents() => new[]
    {
        new ConsentInput(ConsentType.Privacy, true),
        new ConsentInput(ConsentType.TermsOfService, true)
    };

    private static RegisterCandidateRequest Valid() => new(
        "jan@test.local", "Sup3rTajneHaslo!", "Jan", "Kowalski",
        new DateOnly(2000, 1, 1), RequiredConsents());

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.TestValidate(Valid());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Underage_fails_on_date_of_birth()
    {
        var result = _validator.TestValidate(Valid() with { DateOfBirth = new DateOnly(2015, 1, 1) });
        result.ShouldHaveValidationErrorFor(x => x.DateOfBirth);
    }

    [Fact]
    public void Missing_terms_consent_fails()
    {
        var request = Valid() with { Consents = new[] { new ConsentInput(ConsentType.Privacy, true) } };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Consents);
    }

    [Fact]
    public void Invalid_email_fails()
    {
        var result = _validator.TestValidate(Valid() with { Email = "nie-email" });
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Short_password_fails()
    {
        var result = _validator.TestValidate(Valid() with { Password = "krotkie1A" });
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}
