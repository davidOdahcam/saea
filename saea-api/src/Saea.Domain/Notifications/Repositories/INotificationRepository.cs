using Saea.Domain.Notifications.Entities;
using Saea.Domain.Repositories;

namespace Saea.Domain.Notifications.Repositories;

public interface INotificationRepository : IRepository<Notification>
{
    /// <summary>
    /// Mesma regra de <see cref="Notification.IsDueAt"/>, dos mais antigos para os mais novos,
    /// acompanhados para alteração.
    /// </summary>
    Task<IReadOnlyList<Notification>> ListDueAsync(DateTime utcNow, int maxAttempts, int limit, CancellationToken ct = default);
}
