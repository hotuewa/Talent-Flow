using TalentFlow.Application.Common;
using TalentFlow.Application.Common.Exceptions;
using TalentFlow.Application.Features.Candidates.Dtos;
using TalentFlow.Application.Features.Skills;
using TalentFlow.Domain.Entities;
using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Candidates;

public sealed class CandidateService : ICandidateService
{
    private readonly ICandidateProfileRepository _profiles;
    private readonly ISkillRepository _skills;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public CandidateService(
        ICandidateProfileRepository profiles, ISkillRepository skills,
        ICurrentUser currentUser, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _profiles = profiles;
        _skills = skills;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<CandidateProfileResponse> GetMyProfileAsync(CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var profile = await _profiles.GetByUserIdAsync(userId, cancellationToken);
        var skills = await _profiles.GetSkillsAsync(userId, cancellationToken);

        return profile is null
            ? EmptyProfile(userId)
            : Map(profile, skills);
    }

    public async Task<CandidateProfileResponse> UpdateMyProfileAsync(UpdateCandidateProfileRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUser();

        var profile = await _profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = new CandidateProfile(userId, _clock.UtcNow);
            _profiles.AddProfile(profile);
        }

        profile.Update(request.Headline, request.Bio, request.LocationCity,
            request.YearsOfExperience, request.IsOpenToWork, request.Visibility, _clock.UtcNow);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var skills = await _profiles.GetSkillsAsync(userId, cancellationToken);
        return Map(profile, skills);
    }

    public async Task SetMySkillsAsync(SetCandidateSkillsRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUser();

        var distinctIds = request.Skills.Select(s => s.SkillId).Distinct().ToList();
        var existing = await _skills.GetByIdsAsync(distinctIds, cancellationToken);
        if (existing.Count != distinctIds.Count)
            throw new ValidationException("skills", "Niektóre wskazane umiejętności nie istnieją.");

        var profile = await _profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = new CandidateProfile(userId, _clock.UtcNow);
            _profiles.AddProfile(profile);
        }

        var candidateSkills = request.Skills
            .Select(s => new CandidateSkill(userId, s.SkillId, s.Level))
            .ToList();

        await _profiles.ReplaceSkillsAsync(userId, candidateSkills, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<CandidateProfileResponse> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await _profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
            throw new NotFoundException("Profil kandydata nie istnieje.");

        if (profile.Visibility == ProfileVisibility.Private && userId != _currentUser.UserId)
            throw new NotFoundException("Profil kandydata nie istnieje.");

        var skills = await _profiles.GetSkillsAsync(userId, cancellationToken);
        return Map(profile, skills);
    }

    public async Task<Paginated<CandidateListItemResponse>> SearchAsync(
        bool? openToWork, Guid? skillId, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _profiles.SearchPublicAsync(openToWork, skillId, page, pageSize, cancellationToken);
        var list = items
            .Select(p => new CandidateListItemResponse(p.UserId, p.Headline, p.LocationCity, p.YearsOfExperience, p.IsOpenToWork))
            .ToList();

        return new Paginated<CandidateListItemResponse>(list, page, pageSize, total);
    }

    private Guid RequireUser() => _currentUser.UserId ?? throw new ForbiddenException("Wymagane uwierzytelnienie.");

    private static CandidateProfileResponse EmptyProfile(Guid userId) =>
        new(userId, null, null, null, 0, true, ProfileVisibility.Public.ToString(), Array.Empty<CandidateSkillResponse>());

    private static CandidateProfileResponse Map(CandidateProfile p, IReadOnlyList<CandidateSkill> skills) => new(
        p.UserId, p.Headline, p.Bio, p.LocationCity, p.YearsOfExperience, p.IsOpenToWork, p.Visibility.ToString(),
        skills.Select(s => new CandidateSkillResponse(s.SkillId, s.Skill?.Name ?? string.Empty, s.Level.ToString())).ToList());
}
