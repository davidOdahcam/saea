using Saea.Domain.Buildings.Entities;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;

namespace Saea.Domain.Buildings.Repositories;

public interface IBuildingRepository : IRepository<Building>
{
    Task<IReadOnlyList<Building>> ListWithOperatingHoursAsync(CancellationToken ct = default);
    Task<Building?> GetWithOperatingHoursAsync(Guid buildingId, CancellationToken ct = default);
    Task<ResourceLocation?> FindResourceAsync(ResourceType type, Guid resourceId, CancellationToken ct = default);
    Task<ResourceLocation?> FindResourceByCheckInCodeAsync(string code, CancellationToken ct = default);
}
