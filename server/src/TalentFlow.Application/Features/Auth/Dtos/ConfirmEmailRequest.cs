namespace TalentFlow.Application.Features.Auth.Dtos;

public record ConfirmEmailRequest(string Email, string Token);
