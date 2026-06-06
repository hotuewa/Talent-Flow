using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Submissions;
using TalentFlow.Application.Features.Submissions.Dtos;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.UnitTests.Submissions;

public class SubmissionServiceTests
{
    private readonly ISubmissionRepository _submissions = Substitute.For<ISubmissionRepository>();
    private readonly IChallengeRepository _challenges = Substitute.For<IChallengeRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly SubmissionService _sut;

    private readonly Guid _candidateId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();

    public SubmissionServiceTests()
    {
        _clock.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _currentUser.UserId.Returns(_candidateId);
        _sut = new SubmissionService(_submissions, _challenges, _currentUser, _unitOfWork, _clock);
    }

    private Challenge DraftChallenge() =>
        new(_companyId, Guid.NewGuid(), "Zadanie", "Opis", ChallengeDifficulty.Mid, null, _clock.UtcNow);

    private Challenge PublishedChallenge(DateTime? deadline = null)
    {
        var challenge = new Challenge(_companyId, Guid.NewGuid(), "Zadanie", "Opis", ChallengeDifficulty.Mid, deadline, _clock.UtcNow);
        challenge.Publish(_clock.UtcNow);
        return challenge;
    }

    private static CreateSubmissionRequest Request() => new("https://github.com/me/solution", null);

    [Fact]
    public async Task SubmitAsync_to_unpublished_challenge_throws_NotFound()
    {
        var draft = DraftChallenge();
        _challenges.GetByIdAsync(draft.Id, Arg.Any<CancellationToken>()).Returns(draft);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.SubmitAsync(draft.Id, Request(), CancellationToken.None));
    }

    [Fact]
    public async Task SubmitAsync_duplicate_throws_Conflict()
    {
        var challenge = PublishedChallenge();
        _challenges.GetByIdAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);
        _submissions.ExistsAsync(challenge.Id, _candidateId, Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.SubmitAsync(challenge.Id, Request(), CancellationToken.None));
    }

    [Fact]
    public async Task SubmitAsync_past_deadline_throws_Conflict()
    {
        var challenge = PublishedChallenge(deadline: _clock.UtcNow.AddDays(-1));
        _challenges.GetByIdAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.SubmitAsync(challenge.Id, Request(), CancellationToken.None));
    }

    [Fact]
    public async Task SubmitAsync_creates_submission_with_status_Submitted()
    {
        var challenge = PublishedChallenge();
        _challenges.GetByIdAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);
        _submissions.ExistsAsync(challenge.Id, _candidateId, Arg.Any<CancellationToken>()).Returns(false);

        var result = await _sut.SubmitAsync(challenge.Id, Request(), CancellationToken.None);

        Assert.Equal("Submitted", result.Status);
        Assert.Equal(_candidateId, result.CandidateUserId);
        _submissions.Received(1).Add(Arg.Any<Submission>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
