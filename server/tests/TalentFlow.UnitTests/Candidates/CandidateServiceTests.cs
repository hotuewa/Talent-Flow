using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Candidates;
using TalentFlow.Application.Features.Candidates.Dtos;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.UnitTests.Candidates;

public class CandidateServiceTests
{
    private readonly ICandidateProfileRepository _profiles = Substitute.For<ICandidateProfileRepository>();
    private readonly ISkillRepository _skills = Substitute.For<ISkillRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly CandidateService _sut;

    public CandidateServiceTests()
    {
        _clock.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _sut = new CandidateService(_profiles, _skills, _currentUser, _unitOfWork, _clock);
    }

    [Fact]
    public async Task GetByUserIdAsync_private_profile_hidden_from_non_owner_throws_NotFound()
    {
        var ownerId = Guid.NewGuid();
        var profile = new CandidateProfile(ownerId, _clock.UtcNow);
        profile.Update(null, null, null, 0, true, ProfileVisibility.Private, _clock.UtcNow);
        _profiles.GetByUserIdAsync(ownerId, Arg.Any<CancellationToken>()).Returns(profile);
        _currentUser.UserId.Returns(Guid.NewGuid()); // ktoś inny

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByUserIdAsync(ownerId, CancellationToken.None));
    }

    [Fact]
    public async Task SetMySkillsAsync_with_unknown_skill_throws_Validation()
    {
        _currentUser.UserId.Returns(Guid.NewGuid());
        _skills.GetByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Skill>());

        var request = new SetCandidateSkillsRequest(new[]
        {
            new CandidateSkillInput(Guid.NewGuid(), SkillLevel.Beginner)
        });

        await Assert.ThrowsAsync<ValidationException>(() => _sut.SetMySkillsAsync(request, CancellationToken.None));
    }
}
