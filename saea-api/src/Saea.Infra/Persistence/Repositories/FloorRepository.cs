using Microsoft.EntityFrameworkCore;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Buildings.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class FloorRepository(SaeaDbContext db) : Repository<Floor>(db), IFloorRepository
{
    public async Task<IReadOnlyList<Floor>> ListByBuildingAsync(Guid buildingId, CancellationToken ct = default)
        => await Set.AsNoTracking().Where(f => f.BuildingId == buildingId).OrderBy(f => f.Level).ToListAsync(ct);

    public Task<Floor?> GetWithResourcesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default)
        => Set.AsNoTracking()
            .Include(f => f.Rooms).ThenInclude(r => r.Desks)
            .AsSplitQuery()
            .FirstOrDefaultAsync(f => f.Id == floorId && f.BuildingId == buildingId, ct);
}
