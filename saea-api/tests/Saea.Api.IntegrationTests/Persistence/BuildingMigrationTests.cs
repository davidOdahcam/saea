using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class BuildingMigrationTests(SaeaApiFactory factory)
{
    private const string MigrationBeforeRename = "20261031011208_AddCheckIn";

    [Fact]
    public async Task Estrutura_e_bloqueios_existentes_passam_para_o_edificio()
    {
        await using var db = new SaeaDbContext(new DbContextOptionsBuilder<SaeaDbContext>()
            .UseSqlServer(factory.ConnectionStringFor("SaeaBuildingMigrationTests")).Options);
        await db.Database.EnsureDeletedAsync();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(MigrationBeforeRename);

        Guid pavilion = Guid.NewGuid(), floor = Guid.NewGuid(), manager = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO Users (Id, Email, FullName, PasswordHash, Role, IsActive, CreatedAt)
                VALUES ({manager}, 'gestor@saea.ufrrj.br', N'Gestor', 'hash', 2, 1, SYSUTCDATETIME());
            INSERT INTO Pavilions (Id, Code, Name, MinAdvanceMinutes, MaxAdvanceDays, SlotMinutes, CreatedAt)
                VALUES ({pavilion}, 'MIG', N'Biblioteca', 5, 30, 30, SYSUTCDATETIME());
            INSERT INTO OperatingHours (Id, PavilionId, DayOfWeek, OpensAt, ClosesAt, IsClosed, CreatedAt)
                VALUES (NEWID(), {pavilion}, 1, '08:00', '20:00', 0, SYSUTCDATETIME());
            INSERT INTO Floors (Id, PavilionId, Code, Name, Level, CreatedAt)
                VALUES ({floor}, {pavilion}, 'MIG01', N'Andar', 1, SYSUTCDATETIME());
            INSERT INTO Rooms (Id, FloorId, ExternalId, Name, IsReservable, CreatedAt)
                VALUES (NEWID(), {floor}, 'ROOM-MIG01S001', N'Cabine', 1, SYSUTCDATETIME());
            INSERT INTO Blocks (Id, TargetType, PavilionId, StartsAt, EndsAt, Reason, CreatedById, CreatedAt)
                VALUES (NEWID(), 1, {pavilion}, '2026-11-20T11:00:00', '2026-11-20T23:00:00', N'Feriado', {manager}, SYSUTCDATETIME());
            """);

        await migrator.MigrateAsync();

        var building = await db.Buildings.Include(b => b.Floors).ThenInclude(f => f.Rooms).Include(b => b.OperatingHours).SingleAsync();
        Assert.Equal((pavilion, "MIG", "Biblioteca"), (building.Id, building.Code, building.Name));
        Assert.Equal("ROOM-MIG01S001", Assert.Single(Assert.Single(building.Floors).Rooms).ExternalId);
        Assert.Equal(DayOfWeek.Monday, Assert.Single(building.OperatingHours).DayOfWeek);
        var block = await db.Blocks.SingleAsync();
        Assert.Equal((BlockTargetType.Building, pavilion), (block.TargetType, block.BuildingId));

        await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlAsync($"""
            INSERT INTO Blocks (Id, TargetType, BuildingId, StartsAt, EndsAt, Reason, CreatedById, CreatedAt)
                VALUES (NEWID(), 1, NULL, '2026-11-21T11:00:00', '2026-11-21T23:00:00', N'Sem alvo', {manager}, SYSUTCDATETIME())
            """));
        await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlAsync($"""
            INSERT INTO Floors (Id, BuildingId, Code, Name, Level, CreatedAt)
                VALUES (NEWID(), {Guid.NewGuid()}, 'MIG02', N'Sem edifício', 2, SYSUTCDATETIME())
            """));
    }
}
