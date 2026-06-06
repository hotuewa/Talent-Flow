using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Billing;
using TalentFlow.Application.Features.Challenges.Dtos;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Domain;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Challenges;

public sealed class ChallengeService : IChallengeService
{
    private readonly IChallengeRepository _challenges;
    private readonly ISkillRepository _skills;
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public ChallengeService(
        IChallengeRepository challenges, ISkillRepository skills, ISubscriptionRepository subscriptions,
        ICurrentUser currentUser, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _challenges = challenges;
        _skills = skills;
        _subscriptions = subscriptions;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<ChallengeResponse> CreateAsync(CreateChallengeRequest request, CancellationToken cancellationToken)
    {
        var companyId = RequireCompany();
        var skills = await ValidateSkillsAsync(request.SkillIds, cancellationToken);

        var challenge = new Challenge(
            companyId, _currentUser.UserId!.Value, request.Title.Trim(), request.Description,
            request.Difficulty, request.Deadline, _clock.UtcNow);

        _challenges.Add(challenge);
        await _unitOfWork.SaveChangesAsync(cancellationToken); // generuje challenge.Id

        await _challenges.ReplaceSkillsAsync(challenge.Id, ToChallengeSkills(challenge.Id, skills), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await ToResponseAsync(challenge.Id, cancellationToken);
    }

    public async Task<ChallengeResponse> UpdateAsync(Guid id, UpdateChallengeRequest request, CancellationToken cancellationToken)
    {
        var challenge = await GetOwnedAsync(id, cancellationToken);
        if (challenge.Status == ChallengeStatus.Archived)
            throw new ConflictException("Zarchiwizowanego zadania nie można edytować.");

        var skills = await ValidateSkillsAsync(request.SkillIds, cancellationToken);

        challenge.UpdateDetails(request.Title.Trim(), request.Description, request.Difficulty, request.Deadline, _clock.UtcNow);
        await _challenges.ReplaceSkillsAsync(challenge.Id, ToChallengeSkills(challenge.Id, skills), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await ToResponseAsync(challenge.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var challenge = await GetOwnedAsync(id, cancellationToken);

        // Draft → twarde usunięcie; opublikowane/zamknięte → archiwizacja (zachowujemy zgłoszenia).
        if (challenge.Status == ChallengeStatus.Draft)
            _challenges.Remove(challenge);
        else
            challenge.Archive(_clock.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<ChallengeResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var challenge = await _challenges.GetByIdAsync(id, cancellationToken);
        if (challenge is null)
            throw new NotFoundException("Zadanie nie istnieje.");

        if (challenge.Status != ChallengeStatus.Published && challenge.CompanyId != _currentUser.CompanyId)
            throw new NotFoundException("Zadanie nie istnieje.");

        var skills = await _challenges.GetSkillsForChallengeAsync(id, cancellationToken);
        return Map(challenge, skills);
    }

    public async Task<Paginated<ChallengeResponse>> GetPublishedAsync(
        ChallengeDifficulty? difficulty, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _challenges.GetPublishedAsync(difficulty, page, pageSize, cancellationToken);
        var mapped = await MapManyAsync(items, cancellationToken);
        return new Paginated<ChallengeResponse>(mapped, page, pageSize, total);
    }

    public async Task<IReadOnlyList<ChallengeResponse>> GetMyCompanyChallengesAsync(CancellationToken cancellationToken)
    {
        var companyId = RequireCompany();
        var items = await _challenges.GetByCompanyAsync(companyId, cancellationToken);
        return await MapManyAsync(items, cancellationToken);
    }

    public async Task<ChallengeResponse> PublishAsync(Guid id, CancellationToken cancellationToken)
    {
        var challenge = await GetOwnedAsync(id, cancellationToken);

        if (!challenge.IsDraft)
            throw new ConflictException("Opublikować można tylko zadanie w stanie Draft.");

        // Limit aktywnych zadań zależny od planu subskrypcji (aktywna subskrypcja → jej plan; inaczej Free).
        var subscription = await _subscriptions.GetByCompanyAsync(challenge.CompanyId, cancellationToken);
        var plan = subscription?.Status == SubscriptionStatus.Active ? subscription.Plan : SubscriptionPlan.Free;
        var limit = PlanLimits.ActiveChallengeLimit(plan);

        var activeCount = await _challenges.CountPublishedByCompanyAsync(challenge.CompanyId, cancellationToken);
        if (activeCount >= limit)
            throw new ForbiddenException(
                $"Plan {plan} pozwala na {limit} aktywnych zadań. Zamknij istniejące lub zmień plan.");

        challenge.Publish(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(challenge.Id, cancellationToken);
    }

    public async Task<ChallengeResponse> CloseAsync(Guid id, CancellationToken cancellationToken)
    {
        var challenge = await GetOwnedAsync(id, cancellationToken);

        if (!challenge.IsPublished)
            throw new ConflictException("Zamknąć można tylko opublikowane zadanie.");

        challenge.Close(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(challenge.Id, cancellationToken);
    }

    private async Task<IReadOnlyList<Skill>> ValidateSkillsAsync(IReadOnlyList<Guid>? skillIds, CancellationToken cancellationToken)
    {
        if (skillIds is null || skillIds.Count == 0)
            return Array.Empty<Skill>();

        var distinct = skillIds.Distinct().ToList();
        var skills = await _skills.GetByIdsAsync(distinct, cancellationToken);
        if (skills.Count != distinct.Count)
            throw new ValidationException("skillIds", "Niektóre wskazane umiejętności nie istnieją.");

        return skills;
    }

    private static IReadOnlyList<ChallengeSkill> ToChallengeSkills(Guid challengeId, IReadOnlyList<Skill> skills) =>
        skills.Select(s => new ChallengeSkill(challengeId, s.Id)).ToList();

    private async Task<ChallengeResponse> ToResponseAsync(Guid id, CancellationToken cancellationToken)
    {
        var challenge = await _challenges.GetByIdAsync(id, cancellationToken);
        var skills = await _challenges.GetSkillsForChallengeAsync(id, cancellationToken);
        return Map(challenge!, skills);
    }

    private async Task<IReadOnlyList<ChallengeResponse>> MapManyAsync(IReadOnlyList<Challenge> challenges, CancellationToken cancellationToken)
    {
        var ids = challenges.Select(c => c.Id).ToList();
        var allSkills = await _challenges.GetSkillsForChallengesAsync(ids, cancellationToken);
        var byChallenge = allSkills
            .GroupBy(cs => cs.ChallengeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ChallengeSkill>)g.ToList());

        return challenges
            .Select(c => Map(c, byChallenge.GetValueOrDefault(c.Id, Array.Empty<ChallengeSkill>())))
            .ToList();
    }

    private async Task<Challenge> GetOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        var companyId = RequireCompany();
        var challenge = await _challenges.GetByIdAsync(id, cancellationToken);

        if (challenge is null || challenge.CompanyId != companyId)
            throw new NotFoundException("Zadanie nie istnieje.");

        return challenge;
    }

    private Guid RequireCompany() =>
        _currentUser.CompanyId ?? throw new ForbiddenException("Wymagane konto firmowe z przypisaną firmą.");

    private static ChallengeResponse Map(Challenge c, IReadOnlyList<ChallengeSkill> skills) => new(
        c.Id, c.CompanyId, c.Company?.Name ?? string.Empty, c.Title, c.Description,
        c.Difficulty.ToString(), c.Status.ToString(), c.PublishedAt, c.Deadline,
        skills.Select(cs => new ChallengeSkillResponse(cs.SkillId, cs.Skill?.Name ?? string.Empty)).ToList());
}
