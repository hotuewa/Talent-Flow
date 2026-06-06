using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Challenges;
using TalentFlow.Application.Features.Submissions.Dtos;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Submissions;

public sealed class SubmissionService : ISubmissionService
{
    private readonly ISubmissionRepository _submissions;
    private readonly IChallengeRepository _challenges;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public SubmissionService(
        ISubmissionRepository submissions, IChallengeRepository challenges,
        ICurrentUser currentUser, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _submissions = submissions;
        _challenges = challenges;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<SubmissionResponse> SubmitAsync(Guid challengeId, CreateSubmissionRequest request, CancellationToken cancellationToken)
    {
        var candidateId = RequireUser();

        var challenge = await _challenges.GetByIdAsync(challengeId, cancellationToken);
        if (challenge is null || challenge.Status != ChallengeStatus.Published)
            throw new NotFoundException("Zadanie nie istnieje lub nie jest dostępne do zgłoszeń.");

        if (challenge.Deadline.HasValue && _clock.UtcNow > challenge.Deadline.Value)
            throw new ConflictException("Termin zgłoszeń do tego zadania minął.");

        if (await _submissions.ExistsAsync(challengeId, candidateId, cancellationToken))
            throw new ConflictException("Już zgłosiłeś rozwiązanie do tego zadania.");

        var submission = new Submission(challengeId, candidateId, request.SolutionUrl.Trim(), request.Notes, _clock.UtcNow);
        _submissions.Add(submission);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(submission, challenge.Title);
    }

    public async Task<Paginated<SubmissionResponse>> GetForChallengeAsync(
        Guid challengeId, SubmissionStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var companyId = RequireCompany();

        var challenge = await _challenges.GetByIdAsync(challengeId, cancellationToken);
        if (challenge is null || challenge.CompanyId != companyId)
            throw new NotFoundException("Zadanie nie istnieje.");

        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _submissions.GetByChallengeAsync(challengeId, status, page, pageSize, cancellationToken);
        return new Paginated<SubmissionResponse>(
            items.Select(s => Map(s, challenge.Title)).ToList(), page, pageSize, total);
    }

    public async Task<IReadOnlyList<SubmissionResponse>> GetMyAsync(CancellationToken cancellationToken)
    {
        var candidateId = RequireUser();
        var items = await _submissions.GetByCandidateAsync(candidateId, cancellationToken);
        return items.Select(s => Map(s, s.Challenge?.Title ?? string.Empty)).ToList();
    }

    public async Task<SubmissionResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var submission = await _submissions.GetByIdAsync(id, cancellationToken);
        if (submission is null)
            throw new NotFoundException("Zgłoszenie nie istnieje.");

        var isAuthor = submission.CandidateUserId == _currentUser.UserId;
        var isOwner = submission.Challenge is not null && submission.Challenge.CompanyId == _currentUser.CompanyId;
        if (!isAuthor && !isOwner)
            throw new NotFoundException("Zgłoszenie nie istnieje.");

        return Map(submission, submission.Challenge?.Title ?? string.Empty);
    }

    private Guid RequireUser() => _currentUser.UserId ?? throw new ForbiddenException("Wymagane uwierzytelnienie.");
    private Guid RequireCompany() => _currentUser.CompanyId ?? throw new ForbiddenException("Wymagane konto firmowe.");

    private static SubmissionResponse Map(Submission s, string challengeTitle) => new(
        s.Id, s.ChallengeId, challengeTitle, s.CandidateUserId, s.SolutionUrl, s.Notes, s.Status.ToString(), s.SubmittedAt);
}
