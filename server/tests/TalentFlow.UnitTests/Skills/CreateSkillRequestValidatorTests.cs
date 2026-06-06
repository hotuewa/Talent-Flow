using FluentValidation.TestHelper;
using TalentFlow.Application.Features.Skills.Dtos;
using TalentFlow.Application.Features.Skills.Validators;

namespace TalentFlow.UnitTests.Skills;

public class CreateSkillRequestValidatorTests
{
    private readonly CreateSkillRequestValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("a")] // za krótkie (min 2)
    public void Invalid_name_fails(string name)
    {
        var result = _validator.TestValidate(new CreateSkillRequest(name));
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData("C#")]
    [InlineData("React")]
    public void Valid_name_passes(string name)
    {
        var result = _validator.TestValidate(new CreateSkillRequest(name));
        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }
}
