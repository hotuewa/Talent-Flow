using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Application.Features.Skills.Dtos;
using TalentFlow.Domain.Entities;

namespace TalentFlow.UnitTests.Skills;

public class SkillServiceTests
{
    private readonly ISkillRepository _repo = Substitute.For<ISkillRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly SkillService _sut;

    public SkillServiceTests() => _sut = new SkillService(_repo, _unitOfWork);

    [Fact]
    public async Task CreateAsync_throws_Conflict_when_name_exists()
    {
        _repo.ExistsByNameAsync("React", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateAsync(new CreateSkillRequest("React"), CancellationToken.None));

        _repo.DidNotReceive().Add(Arg.Any<Skill>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_trims_name_generates_slug_and_saves()
    {
        _repo.ExistsByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repo.ExistsBySlugAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _sut.CreateAsync(new CreateSkillRequest("  React Native  "), CancellationToken.None);

        Assert.Equal("React Native", result.Name);   // przycięte
        Assert.Equal("react-native", result.Slug);    // slug
        _repo.Received(1).Add(Arg.Is<Skill>(s => s.Name == "React Native" && s.Slug == "react-native"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_appends_suffix_when_slug_taken()
    {
        _repo.ExistsByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _repo.ExistsBySlugAsync("c", Arg.Any<CancellationToken>()).Returns(true);   // "C#" -> "c" zajęty
        _repo.ExistsBySlugAsync("c-2", Arg.Any<CancellationToken>()).Returns(false);

        var result = await _sut.CreateAsync(new CreateSkillRequest("C#"), CancellationToken.None);

        Assert.Equal("c-2", result.Slug);
    }
}
