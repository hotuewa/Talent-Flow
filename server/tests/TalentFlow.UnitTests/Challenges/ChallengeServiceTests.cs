using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.UnitTests.Challenges;

public class ChallengeServiceTests
{
    private readonly IChallengeRepository _repo = Substitute.For<IChallengeRepository>();
    private readonly ISkillRepository _skills = Substitute.For<ISkillRepository>();
    private readonly TalentFlow.Application.Features.Billing.ISubscriptionRepository _subscriptions
        = Substitute.For<TalentFlow.Application.Features.Billing.ISubscriptionRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly ChallengeService _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    public ChallengeServiceTests()
    {
        _clock.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _sut = new ChallengeService(_repo, _skills, _subscriptions, _currentUser, _unitOfWork, _clock);
    }

    private void AsCompany()
    {
        _currentUser.CompanyId.Returns(_companyId);
        _currentUser.UserId.Returns(_userId);
    }

    private Challenge DraftChallenge(Guid? companyId = null) =>
        new(companyId ?? _companyId, _userId, "Zadanie", "Opis", ChallengeDifficulty.Mid, null, _clock.UtcNow);

    [Fact]
    public async Task CreateAsync_without_company_throws_Forbidden()
    {
        _currentUser.CompanyId.Returns((Guid?)null);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.CreateAsync(new CreateChallengeRequest("T", "D", ChallengeDifficulty.Mid, null), CancellationToken.None));
    }

    [Fact]
    public async Task PublishAsync_blocks_when_free_limit_reached()
    {
        AsCompany();
        var challenge = DraftChallenge();
        _repo.GetByIdAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);
        _repo.CountPublishedByCompanyAsync(_companyId, Arg.Any<CancellationToken>()).Returns(1);

        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.PublishAsync(challenge.Id, CancellationToken.None));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PublishAsync_publishes_draft_when_under_limit()
    {
        AsCompany();
        var challenge = DraftChallenge();
        _repo.GetByIdAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);
        _repo.CountPublishedByCompanyAsync(_companyId, Arg.Any<CancellationToken>()).Returns(0);

        var result = await _sut.PublishAsync(challenge.Id, CancellationToken.None);

        Assert.Equal("Published", result.Status);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PublishAsync_on_other_company_challenge_throws_NotFound()
    {
        AsCompany();
        var foreign = DraftChallenge(companyId: Guid.NewGuid());
        _repo.GetByIdAsync(foreign.Id, Arg.Any<CancellationToken>()).Returns(foreign);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.PublishAsync(foreign.Id, CancellationToken.None));
    }

    [Fact]
    public async Task CloseAsync_on_non_published_throws_Conflict()
    {
        AsCompany();
        var challenge = DraftChallenge(); // Draft, nie Published
        _repo.GetByIdAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CloseAsync(challenge.Id, CancellationToken.None));
    }
}
