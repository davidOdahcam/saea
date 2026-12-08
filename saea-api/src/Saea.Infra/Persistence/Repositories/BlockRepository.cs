using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Saea.Domain.Blocks;
using Saea.Domain.Blocks.Entities;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings;
using Saea.Domain.Common;
using Saea.Domain.Enums;

namespace Saea.Infra.Persistence.Repositories;

public class BlockRepository(SaeaDbContext db) : Repository<Block>(db), IBlockRepository
{
    public async Task<IReadOnlyList<Block>> ListOverlappingForFloorAsync(Guid buildingId, Guid floorId, TimeRange period, CancellationToken ct = default)
    {
        var rooms = Db.Rooms.Where(r => r.FloorId == floorId).Select(r => r.Id);
        var desks = Db.Desks.Where(d => rooms.Contains(d.RoomId)).Select(d => d.Id);

        return await Overlapping(period)
            .Where(b => (b.TargetType == BlockTargetType.Building && b.BuildingId == buildingId)
                        || (b.TargetType == BlockTargetType.Room && rooms.Contains(b.RoomId!.Value))
                        || (b.TargetType == BlockTargetType.Desk && desks.Contains(b.DeskId!.Value)))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public Task<Block?> FindAffectingAsync(ResourceLocation resource, TimeRange period, CancellationToken ct = default)
    {
        var deskId = resource.Type == ResourceType.Desk ? resource.Id : (Guid?)null;
        return Overlapping(period)
            .Where(b => (b.TargetType == BlockTargetType.Building && b.BuildingId == resource.BuildingId)
                        || (b.TargetType == BlockTargetType.Room && b.RoomId == resource.RoomId)
                        || (b.TargetType == BlockTargetType.Desk && b.DeskId == deskId))
            .OrderBy(b => b.Period.Start)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<BlockDetails>> ListDetailsAsync(DateTime utcNow, bool includeExpired, Guid? buildingId, CancellationToken ct = default)
    {
        var details = await Details(b => includeExpired
                                         || (b.EndedAt != null && b.EndedAt < b.Period.End ? b.EndedAt.Value : b.Period.End) > utcNow,
                buildingId)
            .ToListAsync(ct);

        var active = details.Where(d => d.Block.IsActiveAt(utcNow)).OrderBy(d => d.Block.Period.Start);
        var expired = details.Where(d => !d.Block.IsActiveAt(utcNow)).OrderByDescending(d => d.Block.Period.Start);
        return active.Concat(expired).ToList();
    }

    public Task<BlockDetails?> GetDetailsAsync(Guid blockId, CancellationToken ct = default)
        => Details(b => b.Id == blockId).FirstOrDefaultAsync(ct);

    /// <summary>Os filtros são aplicados antes da projeção, para virar SQL.</summary>
    private IQueryable<BlockDetails> Details(Expression<Func<Block, bool>> filter, Guid? buildingId = null)
        => from block in Set.AsNoTracking().Where(filter)
           join user in Db.Users on block.CreatedById equals user.Id
           from desk in Db.Desks.Where(d => d.Id == block.DeskId).DefaultIfEmpty()
           from room in Db.Rooms.Where(r => r.Id == (block.RoomId ?? desk!.RoomId)).DefaultIfEmpty()
           from floor in Db.Floors.Where(f => f.Id == room!.FloorId).DefaultIfEmpty()
           join building in Db.Buildings on (Guid?)(block.BuildingId ?? floor!.BuildingId) equals (Guid?)building.Id
           where buildingId == null || building.Id == buildingId
           select new BlockDetails(
               block,
               desk != null ? desk.Name : room != null ? room.Name : building.Name,
               desk != null ? desk.ExternalId : room != null ? room.ExternalId : null,
               desk != null ? room!.Name : null,
               floor != null ? floor.Name : null,
               building.Id,
               building.Code,
               building.Name,
               user.FullName);

    /// <summary>A regra de <see cref="Block.Overlaps"/>, com o fim efetivo por extenso para o EF traduzir em SQL.</summary>
    private IQueryable<Block> Overlapping(TimeRange period)
        => Set.Where(b => b.Period.Start < period.End
                          && period.Start < (b.EndedAt != null && b.EndedAt < b.Period.End ? b.EndedAt.Value : b.Period.End));
}
