using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Features.Submissions;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Infrastructure.Persistence.Repositories;

public sealed class SubmissionRepository : ISubmissionRepository
{
    private readonly AppDbContext _db;

    public SubmissionRepository(AppDbContext db) => _db = db;

    public void Add(Submission submission) => _db.Submissions.Add(submission);

    public Task<Submission?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Submissions.Include(s => s.Challenge).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid challengeId, Guid candidateUserId, CancellationToken cancellationToken) =>
        _db.Submissions.AnyAsync(s => s.ChallengeId == challengeId && s.CandidateUserId == candidateUserId, cancellationToken);

    public async Task<(IReadOnlyList<Submission> Items, int TotalCount)> GetByChallengeAsync(
        Guid challengeId, SubmissionStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.Submissions.AsNoTracking().Where(s => s.ChallengeId == challengeId);
        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(s => s.SubmittedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<IReadOnlyList<Submission>> GetByCandidateAsync(Guid candidateUserId, CancellationToken cancellationToken) =>
        await _db.Submissions
            .AsNoTracking()
            .Include(s => s.Challenge)
            .Where(s => s.CandidateUserId == candidateUserId)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync(cancellationToken);
}
