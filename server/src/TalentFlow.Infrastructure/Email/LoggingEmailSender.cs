using Microsoft.Extensions.Logging;
using TalentFlow.Application.Common;

namespace TalentFlow.Infrastructure.Email;

/// <summary>
/// DEV stub: zamiast wysyłać, loguje treść (w tym link z tokenem) — by deweloper mógł go użyć.
/// Realny dostawca (SendGrid/SMTP) dochodzi w Stage 9; produkcyjnie NIE logujemy treści.
/// </summary>
public sealed class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger) => _logger = logger;

    public Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        _logger.LogInformation("[DEV E-MAIL] Do: {To} | Temat: {Subject}{NewLine}{Body}",
            toEmail, subject, Environment.NewLine, htmlBody);
        return Task.CompletedTask;
    }
}
