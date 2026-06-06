using Microsoft.EntityFrameworkCore;
using TalentFlow.Application.Features.Reviews;
using TalentFlow.Domain.Entities;

namespace TalentFlow.Infrastructure.Persistence.Repositories;

public sealed class ReviewRepository : IReviewRepository
{
    private readonly AppDbContext _db;

    public ReviewRepository(AppDbContext db) => _db = db;

    public void Add(SubmissionReview review) => _db.SubmissionReviews.Add(review);

    public async Task<IReadOnlyList<SubmissionReview>> GetBySubmissionAsync(Guid submissionId, CancellationToken cancellationToken) =>
        await _db.SubmissionReviews
            .AsNoTracking()
            .Where(r => r.SubmissionId == submissionId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
}
