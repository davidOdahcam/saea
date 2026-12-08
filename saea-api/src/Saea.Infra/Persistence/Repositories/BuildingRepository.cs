using Microsoft.EntityFrameworkCore;
using Saea.Domain.Buildings;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Enums;

namespace Saea.Infra.Persistence.Repositories;

public class BuildingRepository(SaeaDbContext db) : Repository<Building>(db), IBuildingRepository
{
    public async Task<IReadOnlyList<Building>> ListWithOperatingHoursAsync(CancellationToken ct = default)
        => await Set.AsNoTracking().Include(b => b.OperatingHours).OrderBy(b => b.Code).ToListAsync(ct);

    public Task<Building?> GetWithOperatingHoursAsync(Guid buildingId, CancellationToken ct = default)
        => Set.Include(b => b.OperatingHours).FirstOrDefaultAsync(b => b.Id == buildingId, ct);

    public Task<ResourceLocation?> FindResourceAsync(ResourceType type, Guid resourceId, CancellationToken ct = default)
        => type == ResourceType.Room
            ? (from room in Db.Rooms
               join floor in Db.Floors on room.FloorId equals floor.Id
               join building in Set on floor.BuildingId equals building.Id
               where room.Id == resourceId
               select new ResourceLocation(room.Id, ResourceType.Room, room.ExternalId, room.Name, room.IsReservable,
                   room.Id, room.Name, floor.Id, floor.Name, building.Id, building.Code, building.Name)).FirstOrDefaultAsync(ct)
            : (from desk in Db.Desks
               join room in Db.Rooms on desk.RoomId equals room.Id
               join floor in Db.Floors on room.FloorId equals floor.Id
               join building in Set on floor.BuildingId equals building.Id
               where desk.Id == resourceId
               select new ResourceLocation(desk.Id, ResourceType.Desk, desk.ExternalId, desk.Name, desk.IsReservable && !room.IsReservable,
                   room.Id, room.Name, floor.Id, floor.Name, building.Id, building.Code, building.Name)).FirstOrDefaultAsync(ct);

    public async Task<ResourceLocation?> FindResourceByCheckInCodeAsync(string code, CancellationToken ct = default)
    {
        var roomId = await Db.Rooms.Where(r => r.CheckInCode == code).Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
        if (roomId is { } room)
            return await FindResourceAsync(ResourceType.Room, room, ct);

        var deskId = await Db.Desks.Where(d => d.CheckInCode == code).Select(d => (Guid?)d.Id).FirstOrDefaultAsync(ct);
        return deskId is { } desk ? await FindResourceAsync(ResourceType.Desk, desk, ct) : null;
    }
}
