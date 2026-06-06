using TalentFlow.Application.Common;

namespace TalentFlow.IntegrationTests.Common;

public record CapturedEmail(string To, string Subject, string Body);

/// <summary>Test double IEmailSender — zapamiętuje wysłane wiadomości (do odczytania tokenu z linku).</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly List<CapturedEmail> _sent = new();
    private readonly object _gate = new();

    public Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        lock (_gate)
            _sent.Add(new CapturedEmail(toEmail, subject, htmlBody));
        return Task.CompletedTask;
    }

    public CapturedEmail? LastTo(string email)
    {
        lock (_gate)
            return _sent.LastOrDefault(e => e.To == email);
    }
}
