using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Application.Common.Settings;
using Saea.Domain.Common;
using Saea.Domain.Notifications.Repositories;
using Saea.Domain.Repositories;

namespace Saea.Application.Notifications;

public interface INotificationDispatcher
{
    /// <summary>Uma falha de envio não interrompe a rodada: o aviso fica para uma próxima tentativa.</summary>
    Task<int> DispatchDueAsync(CancellationToken ct = default);
}

public sealed class NotificationDispatcher(
    INotificationRepository notifications,
    IEmailSender sender,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    IOptions<EmailSettings> settings,
    ILogger<NotificationDispatcher> logger) : INotificationDispatcher
{
    public const int BatchSize = 20;
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(60)];

    public async Task<int> DispatchDueAsync(CancellationToken ct = default)
    {
        var maxAttempts = settings.Value.MaxAttempts;
        var due = await notifications.ListDueAsync(clock.UtcNow, maxAttempts, BatchSize, ct);
        var sent = 0;
        foreach (var notification in due)
        {
            try
            {
                await sender.SendAsync(new EmailMessage(notification.RecipientEmail, notification.RecipientName, notification.Subject, notification.Body, notification.HtmlBody), ct);
                notification.MarkSent(clock.UtcNow);
                sent++;
                logger.NotificationSent(notification.Id, notification.Type, notification.UserId);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                var nextAttemptAt = clock.UtcNow + RetryDelays[Math.Min(notification.Attempts, RetryDelays.Length - 1)];
                notification.MarkFailed(ex.Message, nextAttemptAt);
                if (notification.Attempts < maxAttempts)
                    logger.NotificationFailed(notification.Id, notification.Attempts, maxAttempts, ex.GetType().Name, nextAttemptAt);
                else
                    logger.NotificationAbandoned(notification.Id, notification.Attempts, ex.GetType().Name);
            }

            await unitOfWork.SaveChangesAsync(ct);
        }
        return sent;
    }
}
