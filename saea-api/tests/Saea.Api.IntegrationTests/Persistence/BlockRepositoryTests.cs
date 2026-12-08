using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;
using Saea.Infra.Persistence.Repositories;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class BlockRepositoryTests(SaeaApiFactory factory)
{
    private BlockRepository NewRepository(out SaeaDbContext db)
    {
        db = new SaeaDbContext(new DbContextOptionsBuilder<SaeaDbContext>().UseSqlServer(factory.ConnectionString).Options);
        return new BlockRepository(db);
    }

    [Fact]
    public async Task Bloqueios_do_andar_incluem_os_do_edificio_das_salas_e_das_mesas_do_andar()
    {
        var structure = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var building = await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, WeekdayRange(8, durationMinutes: 600));
        var room = await factory.CreateBlockAsync(BlockTargetType.Room, structure.ReadingRoomId, WeekdayRange(10));
        var desk = await factory.CreateBlockAsync(BlockTargetType.Desk, structure.ReservableDeskId, WeekdayRange(10, 30, 30));
        await factory.CreateBlockAsync(BlockTargetType.Room, other.CabinId, WeekdayRange(10));
        await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(11));

        var repository = NewRepository(out var db);
        await using (db)
        {
            var blocks = await repository.ListOverlappingForFloorAsync(structure.BuildingId, structure.FloorId, WeekdayRange(10), CancellationToken.None);

            Assert.Equal(new[] { building.Id, room.Id, desk.Id }.OrderBy(id => id), blocks.Select(b => b.Id).OrderBy(id => id));
        }
    }

    [Fact]
    public async Task Bloqueio_que_atinge_o_recurso_respeita_a_hierarquia_e_o_encerramento()
    {
        var structure = await factory.CreateStructureAsync();
        var roomBlock = await factory.CreateBlockAsync(BlockTargetType.Room, structure.ReadingRoomId, WeekdayRange(10), "Inventário");
        var ended = await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(8, durationMinutes: 600));
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
            (await dbContext.Blocks.SingleAsync(b => b.Id == ended.Id)).End(manager.Id, DateTime.UtcNow);
            await dbContext.SaveChangesAsync();
        }

        var repository = NewRepository(out var db);
        await using (db)
        {
            var buildings = new BuildingRepository(db);
            var desk = (await buildings.FindResourceAsync(ResourceType.Desk, structure.ReservableDeskId))!;
            var cabin = (await buildings.FindResourceAsync(ResourceType.Room, structure.CabinId))!;

            Assert.Equal(roomBlock.Id, (await repository.FindAffectingAsync(desk, WeekdayRange(10, 30)))?.Id);
            Assert.Null(await repository.FindAffectingAsync(desk, WeekdayRange(11)));
            Assert.Null(await repository.FindAffectingAsync(cabin, WeekdayRange(10)));
        }
    }
}
