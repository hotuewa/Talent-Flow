using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TalentFlow.Application.Features.Auth.Dtos;
using TalentFlow.Domain.Enums;
using TalentFlow.Infrastructure.Identity;
using TalentFlow.IntegrationTests.Common;

namespace TalentFlow.IntegrationTests.Auth;

[Collection("Integration")]
public class PasswordRecoveryApiTests
{
    private readonly TalentFlowApiFactory _factory;
    private readonly HttpClient _client;

    public PasswordRecoveryApiTests(TalentFlowApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ForgotPassword_returns_204_even_for_unknown_email()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/forgot-password",
            new ForgotPasswordRequest($"unknown_{Guid.NewGuid():N}@test.local"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_with_valid_token_allows_login_with_new_password()
    {
        var email = await RegisterAsync();
        var token = await GenerateTokenAsync(email, isEmailConfirmation: false);
        const string newPassword = "NoweMocneHaslo1!";

        var reset = await _client.PostAsJsonAsync("/api/v1/auth/reset-password",
            new ResetPasswordRequest(email, token, newPassword));
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, newPassword));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_with_invalid_token_returns_400()
    {
        var email = await RegisterAsync();

        var reset = await _client.PostAsJsonAsync("/api/v1/auth/reset-password",
            new ResetPasswordRequest(email, "niepoprawny-token", "NoweMocneHaslo1!"));

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmail_with_valid_token_returns_204()
    {
        var email = await RegisterAsync();
        var token = await GenerateTokenAsync(email, isEmailConfirmation: true);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/confirm-email",
            new ConfirmEmailRequest(email, token));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"recover_{Guid.NewGuid():N}@test.local";
        var request = new RegisterCandidateRequest(email, "Sup3rTajneHaslo!", "Jan", "Kowalski",
            new DateOnly(2000, 1, 1),
            new[] { new ConsentInput(ConsentType.Privacy, true), new ConsentInput(ConsentType.TermsOfService, true) });

        (await _client.PostAsJsonAsync("/api/v1/auth/register/candidate", request)).EnsureSuccessStatusCode();
        return email;
    }

    private async Task<string> GenerateTokenAsync(string email, bool isEmailConfirmation)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await userManager.FindByEmailAsync(email);

        return isEmailConfirmation
            ? await userManager.GenerateEmailConfirmationTokenAsync(user!)
            : await userManager.GeneratePasswordResetTokenAsync(user!);
    }
}
