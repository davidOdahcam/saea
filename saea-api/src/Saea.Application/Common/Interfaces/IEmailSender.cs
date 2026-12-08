namespace Saea.Application.Common.Interfaces;

public sealed record EmailMessage(string ToAddress, string ToName, string Subject, string Body, string? HtmlBody = null);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}
