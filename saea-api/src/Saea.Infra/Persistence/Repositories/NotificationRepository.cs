using Microsoft.EntityFrameworkCore;
using Saea.Domain.Notifications.Entities;
using Saea.Domain.Notifications.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class NotificationRepository(SaeaDbContext db) : Repository<Notification>(db), INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> ListDueAsync(DateTime utcNow, int maxAttempts, int limit, CancellationToken ct = default)
        => await Set.Where(n => n.SentAt == null && n.Attempts < maxAttempts && n.NextAttemptAt <= utcNow && n.ExpiresAt > utcNow)
            .OrderBy(n => n.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
}
