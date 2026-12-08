using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations.Entities;

namespace Saea.Domain.Reservations.Repositories;

/// <summary>
/// "Ativa" é a reserva que ocupa o recurso e conta no limite do usuário: Pendente que não começou
/// ou Aprovada que não terminou, menos os não comparecimentos, que liberam o horário.
/// </summary>
public interface IReservationRepository : IRepository<Reservation>
{
    Task<bool> HasConflictAsync(ResourceType resourceType, Guid resourceId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default);
    Task<int> CountActiveByUserAsync(Guid userId, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default);
    Task<IReadOnlySet<Guid>> ListOccupiedResourceIdsAsync(Guid floorId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDetails>> ListDetailsByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDetails>> ListPendingDetailsAsync(DateTime utcNow, Guid? buildingId, CancellationToken ct = default);

    /// <summary>Com from e to, só as que têm algum instante no intervalo [from, to).</summary>
    Task<IReadOnlyList<ReservationDetails>> ListApprovedDetailsAsync(DateTime utcNow, DateTime? from, DateTime? to, Guid? buildingId, CancellationToken ct = default);

    Task<IReadOnlyList<ReservationDetails>> ListActiveDetailsInScopeAsync(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> ListActiveInScopeAsync(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default);
    Task<ReservationDetails?> GetDetailsAsync(Guid reservationId, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDetails>> ListDetailsByIdsAsync(IReadOnlyCollection<Guid> reservationIds, CancellationToken ct = default);

    /// <summary>
    /// Só as aprovadas antes de faltar <paramref name="lead"/> para o início: nas aprovadas depois
    /// disso, o aviso da aprovação já lembrou o autor.
    /// </summary>
    Task<IReadOnlyList<ReservationDetails>> ListDetailsAwaitingReminderAsync(DateTime utcNow, TimeSpan lead, CancellationToken ct = default);

    Task<IReadOnlyList<Reservation>> ListUnfinishedForCheckInAsync(Guid userId, ResourceType resourceType, Guid resourceId, DateTime utcNow, CancellationToken ct = default);
    Task<IReadOnlyList<DateTime>> ListNoShowTimesAsync(Guid userId, DateTime since, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default);
}
