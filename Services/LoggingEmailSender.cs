using ResumeJobMatcher.Interfaces;

namespace ResumeJobMatcher.Services;

/// <summary>Development e-mail sender: writes the message to the log. Replace with SMTP/SendGrid in production.</summary>
public class LoggingEmailSender : IAppEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;
    public LoggingEmailSender(ILogger<LoggingEmailSender> logger) => _logger = logger;

    public Task SendAsync(string to, string subject, string htmlBody)
    {
        _logger.LogInformation("EMAIL to {To} | {Subject} | {Body}", to, subject, htmlBody);
        return Task.CompletedTask;
    }
}
