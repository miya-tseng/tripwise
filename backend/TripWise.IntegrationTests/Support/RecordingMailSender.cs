using System.Collections.Concurrent;
using TripWise.Api.Mail;

namespace TripWise.IntegrationTests.Support;

public sealed class RecordingMailSender : IMailSender
{
    private readonly ConcurrentQueue<MailMessage> _sent = new();

    public IReadOnlyList<MailMessage> SentTo(string email) =>
        _sent.Where(message => message.To == email).ToList();

    public Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
