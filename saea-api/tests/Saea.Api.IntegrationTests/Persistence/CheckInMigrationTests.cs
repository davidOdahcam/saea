using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class CheckInMigrationTests(SaeaApiFactory factory)
{
    private const string MigrationBeforeCheckIn = "20261030151703_CreateBlocks";

    [Fact]
    public async Task Salas_e_mesas_existentes_recebem_codigos_de_check_in_distintos()
    {
        await using var db = new SaeaDbContext(new DbContextOptionsBuilder<SaeaDbContext>()
            .UseSqlServer(factory.ConnectionStringFor("SaeaCheckInMigrationTests")).Options);
        await db.Database.EnsureDeletedAsync();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(MigrationBeforeCheckIn);

        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @Pavilion uniqueidentifier = NEWID(), @Floor uniqueidentifier = NEWID(),
                    @Cabin uniqueidentifier = NEWID(), @Reading uniqueidentifier = NEWID();
            INSERT INTO Pavilions (Id, Code, Name, MinAdvanceMinutes, MaxAdvanceDays, SlotMinutes, CreatedAt)
                VALUES (@Pavilion, 'MIG', N'Pavilhão', 5, 30, 30, SYSUTCDATETIME());
            INSERT INTO Floors (Id, PavilionId, Code, Name, Level, CreatedAt)
                VALUES (@Floor, @Pavilion, 'MIG01', N'Andar', 1, SYSUTCDATETIME());
            INSERT INTO Rooms (Id, FloorId, ExternalId, Name, IsReservable, Capacity, CreatedAt) VALUES
                (@Cabin, @Floor, 'ROOM-MIG01S001', N'Cabine', 1, 4, SYSUTCDATETIME()),
                (@Reading, @Floor, 'ROOM-MIG01S002', N'Leitura', 0, 20, SYSUTCDATETIME());
            INSERT INTO Desks (Id, RoomId, ExternalId, Name, IsReservable, CreatedAt) VALUES
                (NEWID(), @Reading, 'DESK-MIGA-00001', 'DESK-MIGA-00001', 1, SYSUTCDATETIME()),
                (NEWID(), @Reading, 'DESK-MIGA-00002', 'DESK-MIGA-00002', 1, SYSUTCDATETIME());
            """);

        await migrator.MigrateAsync();

        var codes = await db.Rooms.Select(r => r.CheckInCode).Concat(db.Desks.Select(d => d.CheckInCode)).ToListAsync();
        Assert.Equal(4, codes.Count);
        Assert.All(codes, code => Assert.Matches("^[0-9a-f]{32}$", code));
        Assert.Equal(4, codes.Distinct().Count());
    }
}
