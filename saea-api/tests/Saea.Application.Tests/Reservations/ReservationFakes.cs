using System.Linq.Expressions;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Security;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications;
using Saea.Application.Reservations;
using Saea.CrossCutting.Time;
using Saea.Domain.Blocks;
using Saea.Domain.Blocks.Entities;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;
using Saea.Domain.Notifications.Repositories;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Application.Tests.Reservations;

internal sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = utcNow;
    public TimeZoneInfo BusinessTimeZone { get; } = TimeZoneResolver.Resolve(TimeZoneResolver.BrasiliaId);
}

internal class InMemoryRepository<T> : IRepository<T> where T : Entity
{
    public List<T> Items { get; } = [];

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(i => i.Id == id));
    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) => Task.FromResult(Items.AsQueryable().Any(predicate));
    public void Add(T entity) => Items.Add(entity);
    public void Update(T entity) { }
    public void Remove(T entity) => Items.Remove(entity);
}

internal sealed class FakeBuildingRepository : InMemoryRepository<Building>, IBuildingRepository
{
    public Task<IReadOnlyList<Building>> ListWithOperatingHoursAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Building>>(Items.OrderBy(b => b.Code).ToList());

    public Task<Building?> GetWithOperatingHoursAsync(Guid buildingId, CancellationToken ct = default) => GetByIdAsync(buildingId, ct);

    public Task<ResourceLocation?> FindResourceAsync(ResourceType type, Guid resourceId, CancellationToken ct = default)
    {
        var locations =
            from building in Items
            from floor in building.Floors
            from room in floor.Rooms
            from resource in type == ResourceType.Room
                ? [(Id: room.Id, ExternalId: room.ExternalId, Name: room.Name, Reservable: room.IsReservable)]
                : room.Desks.Select(d => (d.Id, d.ExternalId, d.Name, Reservable: d.IsReservable && !room.IsReservable))
            where resource.Id == resourceId
            select new ResourceLocation(resource.Id, type, resource.ExternalId, resource.Name, resource.Reservable,
                room.Id, room.Name, floor.Id, floor.Name, building.Id, building.Code, building.Name);
        return Task.FromResult(locations.FirstOrDefault());
    }

    public Task<ResourceLocation?> FindResourceByCheckInCodeAsync(string code, CancellationToken ct = default)
    {
        var rooms = Items.SelectMany(b => b.Floors).SelectMany(f => f.Rooms).ToList();
        if (rooms.FirstOrDefault(r => r.CheckInCode == code) is { } room)
            return FindResourceAsync(ResourceType.Room, room.Id, ct);
        var desk = rooms.SelectMany(r => r.Desks).FirstOrDefault(d => d.CheckInCode == code);
        return desk is null ? Task.FromResult<ResourceLocation?>(null) : FindResourceAsync(ResourceType.Desk, desk.Id, ct);
    }
}

internal sealed class FakeFloorRepository(FakeBuildingRepository buildings) : InMemoryRepository<Floor>, IFloorRepository
{
    private IEnumerable<Floor> Floors => buildings.Items.SelectMany(b => b.Floors);

    public Task<IReadOnlyList<Floor>> ListByBuildingAsync(Guid buildingId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Floor>>(Floors.Where(f => f.BuildingId == buildingId).OrderBy(f => f.Level).ToList());

    public Task<Floor?> GetWithResourcesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default)
        => Task.FromResult(Floors.FirstOrDefault(f => f.Id == floorId && f.BuildingId == buildingId));
}

internal sealed class FakeReservationRepository(FakeBuildingRepository buildings, FakeNotificationRepository notifications) : InMemoryRepository<Reservation>, IReservationRepository
{
    public Task<bool> HasConflictAsync(ResourceType resourceType, Guid resourceId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => Task.FromResult(Items.Any(r => r.ResourceType == resourceType && r.ResourceId == resourceId && r.IsActiveAt(utcNow, attendance) && r.Period.Overlaps(period)));

    public Task<int> CountActiveByUserAsync(Guid userId, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => Task.FromResult(Items.Count(r => r.UserId == userId && r.IsActiveAt(utcNow, attendance)));

    public Task<IReadOnlySet<Guid>> ListOccupiedResourceIdsAsync(Guid floorId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
    {
        var floor = buildings.Items.SelectMany(b => b.Floors).Single(f => f.Id == floorId);
        var onFloor = floor.Rooms.Select(r => r.Id).Concat(floor.Rooms.SelectMany(r => r.Desks).Select(d => d.Id)).ToHashSet();
        IReadOnlySet<Guid> occupied = Items
            .Where(r => onFloor.Contains(r.ResourceId) && r.IsActiveAt(utcNow, attendance) && r.Period.Overlaps(period))
            .Select(r => r.ResourceId)
            .ToHashSet();
        return Task.FromResult(occupied);
    }

    public Task<IReadOnlyList<ReservationDetails>> ListDetailsByUserAsync(Guid userId, CancellationToken ct = default)
        => DetailsAsync(Items.Where(r => r.UserId == userId).OrderByDescending(r => r.Period.Start), ct);

    public async Task<IReadOnlyList<ReservationDetails>> ListPendingDetailsAsync(DateTime utcNow, Guid? buildingId, CancellationToken ct = default)
        => InBuilding(await DetailsAsync(Items.Where(r => r.Status == ReservationStatus.Pending && r.Period.Start > utcNow).OrderBy(r => r.CreatedAt), ct), buildingId);

    public async Task<IReadOnlyList<ReservationDetails>> ListApprovedDetailsAsync(DateTime utcNow, DateTime? from, DateTime? to, Guid? buildingId, CancellationToken ct = default)
        => InBuilding(await DetailsAsync(
                Items.Where(r => r.Status == ReservationStatus.Approved && r.Period.End > utcNow && (from == null || r.Period.End > from) && (to == null || r.Period.Start < to))
                    .OrderBy(r => r.Period.Start),
                ct),
            buildingId);

    public Task<IReadOnlyList<ReservationDetails>> ListActiveDetailsInScopeAsync(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => throw new NotSupportedException("As reservas afetadas por bloqueio são cobertas pelos testes de integração.");

    public Task<IReadOnlyList<Reservation>> ListActiveInScopeAsync(BlockTargetType targetType, Guid targetId, TimeRange period, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => throw new NotSupportedException("As reservas afetadas por bloqueio são cobertas pelos testes de integração.");

    public async Task<ReservationDetails?> GetDetailsAsync(Guid reservationId, CancellationToken ct = default)
        => (await DetailsAsync(Items.Where(r => r.Id == reservationId), ct)).FirstOrDefault();

    public Task<IReadOnlyList<ReservationDetails>> ListDetailsByIdsAsync(IReadOnlyCollection<Guid> reservationIds, CancellationToken ct = default)
        => DetailsAsync(Items.Where(r => reservationIds.Contains(r.Id)), ct);

    public Task<IReadOnlyList<ReservationDetails>> ListDetailsAwaitingReminderAsync(DateTime utcNow, TimeSpan lead, CancellationToken ct = default)
        => DetailsAsync(Items
                .Where(r => r.Status == ReservationStatus.Approved && r.CheckedInAt is null
                            && r.Period.Start > utcNow && r.Period.Start <= utcNow + lead
                            && r.DecidedAt <= r.Period.Start - lead
                            && !notifications.Items.Any(n => n.ReservationId == r.Id && n.Type == NotificationType.ReservationReminder))
                .OrderBy(r => r.Period.Start),
            ct);

    public Task<IReadOnlyList<Reservation>> ListUnfinishedForCheckInAsync(Guid userId, ResourceType resourceType, Guid resourceId, DateTime utcNow, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Reservation>>(Items
            .Where(r => r.UserId == userId && r.ResourceType == resourceType && r.ResourceId == resourceId
                        && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved) && r.Period.End > utcNow)
            .OrderBy(r => r.Period.Start)
            .ToList());

    public Task<IReadOnlyList<DateTime>> ListNoShowTimesAsync(Guid userId, DateTime since, DateTime utcNow, AttendancePolicy attendance, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<DateTime>>(Items
            .Where(r => r.UserId == userId)
            .Select(r => r.NoShowAt(attendance))
            .OfType<DateTime>()
            .Where(at => at > since && at <= utcNow)
            .Order()
            .ToList());

    private static IReadOnlyList<ReservationDetails> InBuilding(IReadOnlyList<ReservationDetails> details, Guid? buildingId)
        => buildingId is null ? details : details.Where(d => d.Resource.BuildingId == buildingId).ToList();

    private async Task<IReadOnlyList<ReservationDetails>> DetailsAsync(IEnumerable<Reservation> reservations, CancellationToken ct)
    {
        var details = new List<ReservationDetails>();
        foreach (var reservation in reservations)
        {
            var resource = await buildings.FindResourceAsync(reservation.ResourceType, reservation.ResourceId, ct);
            details.Add(new ReservationDetails(reservation, resource!, "Pessoa de Teste", "pessoa@saea.ufrrj.br"));
        }
        return details;
    }
}

internal sealed class FakeBlockRepository(FakeBuildingRepository buildings) : InMemoryRepository<Block>, IBlockRepository
{
    public async Task<IReadOnlyList<Block>> ListOverlappingForFloorAsync(Guid buildingId, Guid floorId, TimeRange period, CancellationToken ct = default)
    {
        var floor = buildings.Items.SelectMany(building => building.Floors).Single(f => f.Id == floorId);
        var locations = new List<ResourceLocation>();
        foreach (var room in floor.Rooms)
        {
            locations.Add((await buildings.FindResourceAsync(ResourceType.Room, room.Id, ct))!);
            foreach (var desk in room.Desks)
                locations.Add((await buildings.FindResourceAsync(ResourceType.Desk, desk.Id, ct))!);
        }
        return Items.Where(b => b.Overlaps(period) && locations.Any(b.Affects)).ToList();
    }

    public Task<Block?> FindAffectingAsync(ResourceLocation resource, TimeRange period, CancellationToken ct = default)
        => Task.FromResult(Items.Where(b => b.Overlaps(period) && b.Affects(resource)).OrderBy(b => b.Period.Start).FirstOrDefault());

    public Task<IReadOnlyList<BlockDetails>> ListDetailsAsync(DateTime utcNow, bool includeExpired, Guid? buildingId, CancellationToken ct = default)
        => throw new NotSupportedException("Os detalhes de bloqueio são cobertos pelos testes de integração.");

    public Task<BlockDetails?> GetDetailsAsync(Guid blockId, CancellationToken ct = default)
        => throw new NotSupportedException("Os detalhes de bloqueio são cobertos pelos testes de integração.");
}

internal sealed class FakeCurrentUser(Guid? userId) : ICurrentUserService
{
    public Guid? UserId { get; set; } = userId;
    public UserRole? Role => UserId is null ? null : UserRole.Member;
    public bool IsAuthenticated => UserId is not null;
}

internal sealed class FakeManagementScope(ManagementScope scope) : IManagementScopeProvider
{
    public ManagementScope Scope { get; set; } = scope;

    public Task<ManagementScope> GetAsync(CancellationToken ct = default) => Task.FromResult(Scope);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }
    public int Transactions { get; private set; }
    public List<string> Locks { get; } = [];

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        Saves++;
        return Task.FromResult(1);
    }

    public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
    {
        Transactions++;
        return operation(ct);
    }

    public Task AcquireLockAsync(string name, CancellationToken ct = default)
    {
        Locks.Add(name);
        return Task.CompletedTask;
    }
}

internal sealed class FakeNotificationRepository : InMemoryRepository<Notification>, INotificationRepository
{
    public Task<IReadOnlyList<Notification>> ListDueAsync(DateTime utcNow, int maxAttempts, int limit, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Notification>>(Items.Where(n => n.IsDueAt(utcNow, maxAttempts)).OrderBy(n => n.CreatedAt).Take(limit).ToList());
}

internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];
    public HashSet<string> FailingAddresses { get; } = [];

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (FailingAddresses.Contains(message.ToAddress))
            throw new IOException("Conexão recusada pelo servidor SMTP.");
        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Edifício aberto de segunda a sábado (8h às 20h, slot de 30 min) com uma cabine reservável (e sua
/// mesa) e uma sala de leitura com duas mesas reserváveis e uma de atendimento. O relógio começa na
/// segunda, 2/11/2026, 9:00 em Brasília.
/// </summary>
internal sealed class ReservationScenario
{
    public static readonly DateTime Monday9h = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);

    public FixedClock Clock { get; } = new(Monday9h);
    public FakeBuildingRepository Buildings { get; } = new();
    public FakeFloorRepository Floors { get; }
    public FakeReservationRepository Reservations { get; }
    public FakeBlockRepository Blocks { get; }
    public FakeUnitOfWork UnitOfWork { get; } = new();
    public ReservationPolicySettings Policy { get; } = new();
    public ReservationPeriodRules PeriodRules { get; }
    public FakeNotificationRepository Notifications { get; } = new();
    public EmailSettings Email { get; } = new() { Enabled = true, SiteUrl = "https://saea.exemplo.br/" };
    public ReservationNotifier Notifier { get; }

    public Building Building { get; }
    public Floor Floor { get; }
    public Room Cabin { get; }
    public Desk CabinDesk { get; }
    public Room ReadingRoom { get; }
    public Desk Desk1 { get; }
    public Desk Desk2 { get; }
    public Desk StaffDesk { get; }

    public ReservationScenario()
    {
        Floors = new FakeFloorRepository(Buildings);
        Reservations = new FakeReservationRepository(Buildings, Notifications);
        Blocks = new FakeBlockRepository(Buildings);
        PeriodRules = new ReservationPeriodRules(Options.Create(Policy), Clock);
        Notifier = new ReservationNotifier(Notifications, Clock, Options.Create(Email), Options.Create(Policy));

        Building = new Building("BCP", "Biblioteca Central");
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday })
            Building.SetOperatingHours(day, new TimeOnly(8, 0), new TimeOnly(20, 0));
        Floor = Building.AddFloor("BCP01", "Pavimento 1", 1, "bcp01");
        Cabin = Floor.AddRoom("ROOM-BCP01S035", "Cabine de estudo", isReservable: true, capacity: 4);
        CabinDesk = Cabin.AddDesk("DESK-RDAF-00040", "", isReservable: false);
        ReadingRoom = Floor.AddRoom("ROOM-BCP01S034", "Acervo/Leitura", isReservable: false, capacity: 150);
        Desk1 = ReadingRoom.AddDesk("DESK-RDAF-00005", "", isReservable: true);
        Desk2 = ReadingRoom.AddDesk("DESK-RDAF-00006", "", isReservable: true);
        StaffDesk = ReadingRoom.AddDesk("DESK-RDAF-00007", "", isReservable: false);
        Buildings.Add(Building);
    }

    public static DateTime Local(int day, int hour, int minute = 0) => new DateTime(2026, 11, day, hour, minute, 0, DateTimeKind.Utc).AddHours(3);

    public Block AddBlock(BlockTargetType type, Guid targetId, TimeRange period, string reason = "Manutenção")
    {
        var block = Block.For(type, targetId, period, reason, Guid.NewGuid());
        Blocks.Add(block);
        return block;
    }

    public Desk AddDeskInAnotherBuilding()
    {
        var other = new Building("OUT", "Outro edifício");
        var room = other.AddFloor("OUT01", "Térreo", 1).AddRoom("ROOM-OUT01S001", "Sala de leitura", isReservable: false, capacity: 10);
        var desk = room.AddDesk("DESK-OUT-00001", "", isReservable: true);
        Buildings.Add(other);
        return desk;
    }

    public Reservation AddApproved(Guid userId, Guid deskId, TimeRange period)
    {
        var reservation = Reservation.ForDesk(userId, deskId, period);
        reservation.Approve(Guid.NewGuid(), Clock.UtcNow);
        Reservations.Add(reservation);
        return reservation;
    }
}
