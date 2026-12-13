using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Mail;

namespace MovieInfoBackend.Auth;

[ExcludeFromCodeCoverage]  // talks to a mail server
public class SmtpLockoutEmailSender : ILockoutEmailSender
{
    public async Task SendAsync(LockoutEmailOptions options, string subject, string body)
    {
        using SmtpClient client = new(options.SmtpHost, options.SmtpPort)
        {
            EnableSsl = options.UseTls,
            Timeout = 10_000,  // milliseconds: the login that caused the lockout is waiting for this
        };
        if (!string.IsNullOrEmpty(options.SmtpUsername))
        {
            client.Credentials = new NetworkCredential(options.SmtpUsername, options.SmtpPassword);
        }

        using MailMessage message = new(options.From!, options.To!, subject, body);
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
        await client.SendMailAsync(message, timeout.Token);
    }
}
