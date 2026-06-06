using TalentFlow.Domain.Enums;

namespace TalentFlow.Application.Features.Auth.Dtos;

public record ConsentInput(ConsentType Type, bool Granted);
