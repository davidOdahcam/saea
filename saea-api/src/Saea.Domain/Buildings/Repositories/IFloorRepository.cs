using Saea.Domain.Buildings.Entities;
using Saea.Domain.Repositories;

namespace Saea.Domain.Buildings.Repositories;

public interface IFloorRepository : IRepository<Floor>
{
    Task<IReadOnlyList<Floor>> ListByBuildingAsync(Guid buildingId, CancellationToken ct = default);
    Task<Floor?> GetWithResourcesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default);
}
