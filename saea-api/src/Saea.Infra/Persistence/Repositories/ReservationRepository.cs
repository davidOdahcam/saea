using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Saea.Domain.Buildings;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class ReservationRepository(SaeaDbContext db) : Repository<Reservation>(db), IReservationRepository
{
    public Task<bool> HasConflictAsync(ResourceType resourceType, Guid resourceId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
    {
        var overlapping = ActiveOverlapping(period, utcNow, attendance);
        return resourceType == ResourceType.Room
            ? overlapping.AnyAsync(r => r.RoomId == resourceId, ct)
            : overlapping.AnyAsync(r => r.DeskId == resourceId, ct);
    }

    public Task<int> CountActiveByUserAsync(Guid userId, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => Active(utcNow, attendance).CountAsync(r => r.UserId == userId, ct);

    public async Task<IReadOnlySet<Guid>> ListOccupiedResourceIdsAsync(Guid floorId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
    {
        var rooms = Db.Rooms.Where(r => r.FloorId == floorId).Select(r => r.Id);
        var desks = Db.Desks.Where(d => rooms.Contains(d.RoomId)).Select(d => d.Id);

        var occupied = await ActiveOverlapping(period, utcNow, attendance)
            .Where(r => (r.RoomId != null && rooms.Contains(r.RoomId.Value)) || (r.DeskId != null && desks.Contains(r.DeskId.Value)))
            .Select(r => r.RoomId ?? r.DeskId)
            .Distinct()
            .ToListAsync(ct);

        return occupied.OfType<Guid>().ToHashSet();
    }

    public async Task<IReadOnlyList<ReservationDetails>> ListDetailsByUserAsync(Guid userId, CancellationToken ct = default)
    {
        var details = await Details(r => r.UserId == userId).ToListAsync(ct);
        return details.OrderByDescending(d => d.Reservation.Period.Start).ToList();
    }

    public async Task<IReadOnlyList<ReservationDetails>> ListPendingDetailsAsync(DateTime utcNow, Guid? buildingId, CancellationToken ct = default)
    {
        var details = await Details(r => r.Status == ReservationStatus.Pending && r.Period.Start > utcNow, buildingId).ToListAsync(ct);
        return details.OrderBy(d => d.Reservation.CreatedAt).ToList();
    }

    public async Task<IReadOnlyList<ReservationDetails>> ListApprovedDetailsAsync(DateTime utcNow, DateTime? from, DateTime? to, Guid? buildingId, CancellationToken ct = default)
    {
        var details = await Details(r => r.Status == ReservationStatus.Approved
                                         && r.Period.End > utcNow
                                         && (from == null || r.Period.End > from)
                                         && (to == null || r.Period.Start < to),
                buildingId)
            .ToListAsync(ct);
        return details.OrderBy(d => d.Reservation.Period.Start).ToList();
    }

    public Task<ReservationDetails?> GetDetailsAsync(Guid reservationId, CancellationToken ct = default)
        => Details(r => r.Id == reservationId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ReservationDetails>> ListDetailsByIdsAsync(IReadOnlyCollection<Guid> reservationIds, CancellationToken ct = default)
        => reservationIds.Count == 0 ? [] : await Details(r => reservationIds.Contains(r.Id)).ToListAsync(ct);

    public async Task<IReadOnlyList<ReservationDetails>> ListDetailsAwaitingReminderAsync(DateTime utcNow, TimeSpan lead, CancellationToken ct = default)
    {
        var until = utcNow + lead;
        var leadMinutes = lead.TotalMinutes;
        var details = await Details(r => r.Status == ReservationStatus.Approved
                                         && r.CheckedInAt == null
                                         && r.Period.Start > utcNow
                                         && r.Period.Start <= until
                                         && r.DecidedAt <= r.Period.Start.AddMinutes(-leadMinutes)
                                         && !Db.Notifications.Any(n => n.ReservationId == r.Id && n.Type == NotificationType.ReservationReminder))
            .ToListAsync(ct);
        return details.OrderBy(d => d.Reservation.Period.Start).ToList();
    }

    public async Task<IReadOnlyList<ReservationDetails>> ListActiveDetailsInScopeAsync(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
    {
        var details = await Details(InScope(targetType, targetId, period, utcNow, attendance)).ToListAsync(ct);
        return details.OrderBy(d => d.Reservation.Period.Start).ToList();
    }

    public async Task<IReadOnlyList<Reservation>> ListActiveInScopeAsync(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => await InScope(targetType, targetId, period, utcNow, attendance).ToListAsync(ct);

    public async Task<IReadOnlyList<Reservation>> ListUnfinishedForCheckInAsync(Guid userId, ResourceType resourceType, Guid resourceId, DateTime utcNow, CancellationToken ct = default)
    {
        var unfinished = Set.Where(r => r.UserId == userId
                                        && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)
                                        && r.Period.End > utcNow);
        var forResource = resourceType == ResourceType.Room
            ? unfinished.Where(r => r.RoomId == resourceId)
            : unfinished.Where(r => r.DeskId == resourceId);
        return await forResource.OrderBy(r => r.Period.Start).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DateTime>> ListNoShowTimesAsync(Guid userId, DateTime since, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
    {
        var earliestStart = since - attendance.CheckInClosesAfter;
        var candidates = await Set.AsNoTracking()
            .Where(r => r.UserId == userId
                        && r.Status == ReservationStatus.Approved
                        && r.CheckedInAt == null
                        && r.Period.Start > earliestStart
                        && r.Period.Start <= utcNow)
            .ToListAsync(ct);

        return candidates
            .Select(r => r.NoShowAt(attendance)!.Value)
            .Where(at => at > since && at <= utcNow)
            .Order()
            .ToList();
    }

    private IQueryable<Reservation> InScope(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance)
    {
        var rooms = targetType switch
        {
            BlockTargetType.Building => Db.Rooms.Where(r => Db.Floors.Any(f => f.Id == r.FloorId && f.BuildingId == targetId)).Select(r => r.Id),
            BlockTargetType.Room => Db.Rooms.Where(r => r.Id == targetId).Select(r => r.Id),
            _ => Db.Rooms.Where(r => false).Select(r => r.Id)
        };
        var desks = targetType == BlockTargetType.Desk
            ? Db.Desks.Where(d => d.Id == targetId).Select(d => d.Id)
            : Db.Desks.Where(d => rooms.Contains(d.RoomId)).Select(d => d.Id);

        return ActiveOverlapping(period, utcNow, attendance)
            .Where(r => (r.RoomId != null && rooms.Contains(r.RoomId.Value)) || (r.DeskId != null && desks.Contains(r.DeskId.Value)));
    }

    /// <summary>Os filtros são aplicados antes da projeção, para virar SQL.</summary>
    private IQueryable<ReservationDetails> Details(Expression<Func<Reservation, bool>> filter, Guid? buildingId = null)
        => Details(Set.Where(filter), buildingId);

    private IQueryable<ReservationDetails> Details(IQueryable<Reservation> source, Guid? buildingId = null)
        => from reservation in source.AsNoTracking()
           join user in Db.Users on reservation.UserId equals user.Id
           from desk in Db.Desks.Where(d => d.Id == reservation.DeskId).DefaultIfEmpty()
           join room in Db.Rooms on reservation.RoomId ?? desk!.RoomId equals room.Id
           join floor in Db.Floors on room.FloorId equals floor.Id
           join building in Db.Buildings on floor.BuildingId equals building.Id
           where buildingId == null || building.Id == buildingId
           select new ReservationDetails(
               reservation,
               new ResourceLocation(
                   desk == null ? room.Id : desk.Id,
                   reservation.ResourceType,
                   desk == null ? room.ExternalId : desk.ExternalId,
                   desk == null ? room.Name : desk.Name,
                   desk == null ? room.IsReservable : desk.IsReservable && !room.IsReservable,
                   room.Id, room.Name, floor.Id, floor.Name, building.Id, building.Code, building.Name),
               user.FullName,
               user.Email);

    /// <summary>A mesma regra de <see cref="Reservation.IsActiveAt"/>: o não comparecimento libera o horário.</summary>
    private IQueryable<Reservation> Active(DateTime utcNow, AttendancePolicy attendance)
    {
        var windowStillOpenAfter = utcNow - attendance.CheckInClosesAfter;
        return Set.Where(r => (r.Status == ReservationStatus.Approved && r.Period.End > utcNow
                               && (r.CheckedInAt != null || r.Period.Start > windowStillOpenAfter))
                              || (r.Status == ReservationStatus.Pending && r.Period.Start > utcNow));
    }

    private IQueryable<Reservation> ActiveOverlapping(TimeRange period, DateTime utcNow, AttendancePolicy attendance)
        => Active(utcNow, attendance).Where(r => r.Period.Start < period.End && period.Start < r.Period.End);
}
