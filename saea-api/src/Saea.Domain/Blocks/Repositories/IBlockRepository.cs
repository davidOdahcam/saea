using Saea.Domain.Blocks.Entities;
using Saea.Domain.Buildings;
using Saea.Domain.Common;
using Saea.Domain.Repositories;

namespace Saea.Domain.Blocks.Repositories;

/// <summary>A sobreposição considera o fim efetivo (<see cref="Block.EffectiveEnd"/>).</summary>
public interface IBlockRepository : IRepository<Block>
{
    Task<IReadOnlyList<Block>> ListOverlappingForFloorAsync(Guid buildingId, Guid floorId, TimeRange period, CancellationToken ct = default);
    Task<Block?> FindAffectingAsync(ResourceLocation resource, TimeRange period, CancellationToken ct = default);

    /// <summary>
    /// Os que ainda valem, em ordem de início, seguidos, se pedido, dos expirados, do mais recente para
    /// o mais antigo.
    /// </summary>
    Task<IReadOnlyList<BlockDetails>> ListDetailsAsync(DateTime utcNow, bool includeExpired, Guid? buildingId, CancellationToken ct = default);

    Task<BlockDetails?> GetDetailsAsync(Guid blockId, CancellationToken ct = default);
}
