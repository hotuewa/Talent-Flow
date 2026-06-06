using NSubstitute;
using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Reviews;
using TalentFlow.Application.Features.Reviews.Dtos;
using TalentFlow.Application.Features.Submissions;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.UnitTests.Reviews;

public class ReviewServiceTests
{
    private readonly IReviewRepository _reviews = Substitute.For<IReviewRepository>();
    private readonly ISubmissionRepository _submissions = Substitute.For<ISubmissionRepository>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly ReviewService _sut;

    public ReviewServiceTests()
    {
        _clock.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _sut = new ReviewService(_reviews, _submissions, _currentUser, _unitOfWork, _clock);
    }

    private static CreateReviewRequest Request() => new(80, "Dobre rozwiązanie", ReviewDecision.Shortlist);

    [Fact]
    public async Task CreateAsync_without_company_throws_Forbidden()
    {
        _currentUser.CompanyId.Returns((Guid?)null);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.CreateAsync(Guid.NewGuid(), Request(), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_for_unknown_submission_throws_NotFound()
    {
        _currentUser.CompanyId.Returns(Guid.NewGuid());
        _currentUser.UserId.Returns(Guid.NewGuid());
        _submissions.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Submission?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.CreateAsync(Guid.NewGuid(), Request(), CancellationToken.None));
    }
}
