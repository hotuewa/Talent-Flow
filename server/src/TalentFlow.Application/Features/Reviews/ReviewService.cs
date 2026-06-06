using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Reviews.Dtos;
using TalentFlow.Application.Features.Submissions;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Reviews;

public sealed class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;
    private readonly ISubmissionRepository _submissions;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public ReviewService(
        IReviewRepository reviews, ISubmissionRepository submissions,
        ICurrentUser currentUser, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _reviews = reviews;
        _submissions = submissions;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<ReviewResponse> CreateAsync(Guid submissionId, CreateReviewRequest request, CancellationToken cancellationToken)
    {
        var submission = await GetOwnedSubmissionAsync(submissionId, cancellationToken);
        var reviewerId = _currentUser.UserId!.Value;

        var review = new SubmissionReview(submissionId, reviewerId, request.Score, request.Comment, request.Decision, _clock.UtcNow);
        _reviews.Add(review);

        // Decyzja oceny przekłada się na status zgłoszenia (widoczny dla kandydata).
        submission.SetStatus(ToStatus(request.Decision), _clock.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(review);
    }

    public async Task<IReadOnlyList<ReviewResponse>> GetForSubmissionAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        await GetOwnedSubmissionAsync(submissionId, cancellationToken);
        var reviews = await _reviews.GetBySubmissionAsync(submissionId, cancellationToken);
        return reviews.Select(Map).ToList();
    }

    private async Task<Submission> GetOwnedSubmissionAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var companyId = _currentUser.CompanyId ?? throw new ForbiddenException("Wymagane konto firmowe.");

        var submission = await _submissions.GetByIdAsync(submissionId, cancellationToken);
        if (submission?.Challenge is null || submission.Challenge.CompanyId != companyId)
            throw new NotFoundException("Zgłoszenie nie istnieje.");

        return submission;
    }

    private static SubmissionStatus ToStatus(ReviewDecision decision) => decision switch
    {
        ReviewDecision.Shortlist => SubmissionStatus.Shortlisted,
        ReviewDecision.Reject => SubmissionStatus.Rejected,
        ReviewDecision.Accept => SubmissionStatus.Accepted,
        _ => SubmissionStatus.UnderReview
    };

    private static ReviewResponse Map(SubmissionReview r) => new(
        r.Id, r.SubmissionId, r.ReviewerUserId, r.Score, r.Comment, r.Decision.ToString(), r.CreatedAt);
}
