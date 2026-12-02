namespace TripWise.Api.Mail;

public sealed class LogMailSender(ILogger<LogMailSender> logger) : IMailSender
{
    public Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mail to {To}: {Subject}\n{Body}", message.To, message.Subject, message.Body);
        return Task.CompletedTask;
    }
}
