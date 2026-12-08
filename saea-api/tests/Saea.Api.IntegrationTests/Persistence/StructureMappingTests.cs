using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Repositories;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class StructureMappingTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task ExternalId_de_sala_e_unico_mesmo_entre_andares_diferentes()
    {
        var existing = await factory.CreateStructureAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        var building = new Building("D" + Guid.NewGuid().ToString("N")[..8], "Outro edifício");
        building.AddFloor("X01", "Andar", 1).AddRoom($"ROOM-{existing.BuildingCode}C1", "Sala repetida", false);
        db.Buildings.Add(building);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());
        Assert.Equal(ErrorCodes.DuplicateRecord, ex.Code);
    }

    [Fact]
    public async Task Excluir_edificio_remove_andares_salas_mesas_e_horarios()
    {
        var structure = await factory.CreateStructureAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();

        db.Buildings.Remove(await db.Buildings.SingleAsync(b => b.Id == structure.BuildingId));
        await db.SaveChangesAsync();

        Assert.False(await db.Floors.AnyAsync(f => f.Id == structure.FloorId));
        Assert.False(await db.Rooms.AnyAsync(r => r.Id == structure.CabinId || r.Id == structure.ReadingRoomId));
        Assert.False(await db.Desks.AnyAsync(d => d.Id == structure.ReservableDeskId));
        Assert.False(await db.OperatingHours.AnyAsync(o => o.BuildingId == structure.BuildingId));
    }
}
