using Microsoft.Extensions.Options;
using Saea.Application.Common.Settings;
using Saea.Domain.Common;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Application.Notifications;

public interface IReservationReminderScheduler
{
    Task<int> ScheduleDueAsync(CancellationToken ct = default);
}

public sealed class ReservationReminderScheduler(
    IReservationRepository reservations,
    IReservationNotifier notifier,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    IOptions<EmailSettings> settings) : IReservationReminderScheduler
{
    public async Task<int> ScheduleDueAsync(CancellationToken ct = default)
    {
        var options = settings.Value;
        if (!options.Enabled || options.ReminderMinutesBefore <= 0)
            return 0;

        var due = await reservations.ListDetailsAwaitingReminderAsync(clock.UtcNow, TimeSpan.FromMinutes(options.ReminderMinutesBefore), ct);
        foreach (var details in due)
            notifier.NotifyReminder(details);

        if (due.Count > 0)
            await unitOfWork.SaveChangesAsync(ct);
        return due.Count;
    }
}
