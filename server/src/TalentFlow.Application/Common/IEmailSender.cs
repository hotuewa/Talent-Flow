namespace TalentFlow.Application.Common;

/// <summary>Wysyłka e-maili. Implementacja stub-logująca (dev); realny dostawca w Stage 9.</summary>
public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken);
}
