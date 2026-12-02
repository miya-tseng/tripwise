using System.Net;
using System.Net.Mail;

namespace TripWise.Api.Mail;

public sealed class SmtpMailSender(MailOptions options) : IMailSender
{
    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        using var client = new SmtpClient(options.Smtp.Host, options.Smtp.Port)
        {
            EnableSsl = options.Smtp.EnableSsl,
            Credentials = string.IsNullOrWhiteSpace(options.Smtp.UserName)
                ? null
                : new NetworkCredential(options.Smtp.UserName, options.Smtp.Password),
        };
        using var mail = new System.Net.Mail.MailMessage(options.From!, message.To, message.Subject, message.Body);
        await client.SendMailAsync(mail, cancellationToken);
    }
}
