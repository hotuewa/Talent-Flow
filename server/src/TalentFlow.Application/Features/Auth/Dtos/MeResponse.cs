namespace TalentFlow.Application.Features.Auth.Dtos;

public record MeResponse(
    Guid Id,
    string Email,
    string[] Roles,
    string DisplayName,
    Guid? CompanyId,
    string? CompanyRole);
