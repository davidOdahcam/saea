using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications.Email;

namespace Saea.Infra.Services;

/// <summary>Uma conexão por mensagem: o volume de avisos é pequeno.</summary>
public sealed class SmtpEmailSender(IOptions<EmailSettings> settings) : IEmailSender
{
    private const int TimeoutMilliseconds = 30_000;

    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var options = settings.Value;
        using var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        mime.Subject = message.Subject;
        mime.Body = Body(message);

        using var client = new SmtpClient { Timeout = TimeoutMilliseconds };
        await client.ConnectAsync(options.Host, options.Port, SocketOptions(options.Security), ct);
        if (!string.IsNullOrEmpty(options.Username))
            await client.AuthenticateAsync(options.Username, options.Password, ct);
        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(quit: true, ct);
    }

    private static MimeEntity Body(EmailMessage message)
    {
        if (message.HtmlBody is not { } html)
            return new TextPart(TextFormat.Plain) { Text = message.Body };

        var builder = new BodyBuilder { TextBody = message.Body, HtmlBody = html };
        if (html.Contains($"cid:{EmailLogo.ContentId}", StringComparison.Ordinal))
        {
            var logo = builder.LinkedResources.Add(EmailLogo.FileName, EmailLogo.ReadPng(), ContentType.Parse(EmailLogo.MediaType));
            logo.ContentId = EmailLogo.ContentId;
        }
        return builder.ToMessageBody();
    }

    private static SecureSocketOptions SocketOptions(EmailSecurity security) => security switch
    {
        EmailSecurity.None => SecureSocketOptions.None,
        EmailSecurity.StartTls => SecureSocketOptions.StartTls,
        EmailSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        _ => SecureSocketOptions.Auto
    };
}
