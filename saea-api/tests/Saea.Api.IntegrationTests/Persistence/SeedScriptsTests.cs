using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class SeedScriptsTests(SaeaApiFactory factory) : IAsyncLifetime
{
    private readonly string _connection = factory.ConnectionStringFor("SaeaSeedTests");

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private SaeaDbContext CreateContext()
        => new(new DbContextOptionsBuilder<SaeaDbContext>().UseSqlServer(_connection).Options);

    private async Task RunSeedAsync()
    {
        await using var connection = new SqlConnection(_connection);
        await connection.OpenAsync();
        foreach (var file in new[] { "seed.sql", "BCP01.sql", "BCP02.sql" })
        {
            var script = await File.ReadAllTextAsync(RepositoryPaths.SqlScript(file));
            if (string.IsNullOrWhiteSpace(script)) continue;
            await using var command = new SqlCommand(script, connection) { CommandTimeout = 120 };
            await command.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task Carga_inicial_cria_a_biblioteca_central_e_pode_ser_repetida()
    {
        await RunSeedAsync();
        await RunSeedAsync();

        await using var db = CreateContext();
        var building = await db.Buildings.Include(b => b.OperatingHours).Include(b => b.Floors).SingleAsync();
        Assert.Equal("BCP", building.Code);
        Assert.Equal((5, 30, 30), (building.MinAdvanceMinutes, building.MaxAdvanceDays, building.SlotMinutes));

        Assert.Equal(5, building.OperatingHours.Count);
        Assert.All(building.OperatingHours, h => Assert.Equal((new TimeOnly(8, 0), new TimeOnly(22, 0)), (h.OpensAt, h.ClosesAt)));
        Assert.Null(building.HoursOn(DayOfWeek.Saturday));
        Assert.Null(building.HoursOn(DayOfWeek.Sunday));

        Assert.Equal(["BCP01:bcp01", "BCP02:bcp02"], building.Floors.OrderBy(f => f.Level).Select(f => $"{f.Code}:{f.SvgKey}"));
        var users = await db.Users.ToDictionaryAsync(u => u.Email, u => (u.Role, u.BuildingId));
        Assert.Equal(3, users.Count);
        Assert.Equal((UserRole.Manager, building.Id), users["gestor@saea.ufrrj.br"]);
        Assert.Equal((UserRole.Admin, (Guid?)null), users["admin@saea.ufrrj.br"]);
        Assert.Equal((UserRole.Member, (Guid?)null), users["aluno@saea.ufrrj.br"]);
    }

    [Theory]
    [InlineData("BCP01", 49, 11, 67)]
    [InlineData("BCP02", 43, 19, 62)]
    public async Task Carga_inicial_cria_as_salas_e_mesas_de_cada_andar(string floorCode, int rooms, int reservableRooms, int reservableDesks)
    {
        await RunSeedAsync();
        await RunSeedAsync();

        await using var db = CreateContext();
        var floor = await db.Floors.Include(f => f.Rooms).ThenInclude(r => r.Desks).SingleAsync(f => f.Code == floorCode);
        Assert.Equal(rooms, floor.Rooms.Count);
        Assert.Equal(reservableRooms, floor.Rooms.Count(r => r.IsReservable));
        Assert.Equal(reservableDesks, floor.Rooms.SelectMany(r => r.Desks).Count(d => d.IsReservable));

        Assert.DoesNotContain(floor.Rooms, r => r.IsReservable && r.Desks.Any(d => d.IsReservable));
        Assert.All(floor.Rooms, r => Assert.StartsWith($"ROOM-{floorCode}S", r.ExternalId));

        var codes = floor.Rooms.Select(r => r.CheckInCode).Concat(floor.Rooms.SelectMany(r => r.Desks).Select(d => d.CheckInCode)).ToList();
        Assert.All(codes, code => Assert.Matches("^[0-9a-f]{32}$", code));
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public async Task Carga_inicial_atualiza_o_nome_das_salas_ja_cadastradas()
    {
        await RunSeedAsync();
        await using (var db = CreateContext())
            await db.Database.ExecuteSqlRawAsync("UPDATE Rooms SET Name = N'Auditorio' WHERE ExternalId = 'ROOM-BCP02S002'");

        await RunSeedAsync();

        await using var check = CreateContext();
        Assert.Equal("Auditório", (await check.Rooms.SingleAsync(r => r.ExternalId == "ROOM-BCP02S002")).Name);
    }

    [Fact]
    public async Task Carga_inicial_corrige_o_horario_antigo_da_biblioteca()
    {
        await RunSeedAsync();
        await using (var db = CreateContext())
            await db.Database.ExecuteSqlRawAsync("""
                UPDATE OperatingHours SET ClosesAt = '20:00';
                INSERT INTO OperatingHours (Id, BuildingId, DayOfWeek, OpensAt, ClosesAt, IsClosed, CreatedAt)
                    SELECT NEWID(), Id, 6, '08:00', '17:00', 0, SYSUTCDATETIME() FROM Buildings WHERE Code = 'BCP';
                """);

        await RunSeedAsync();

        await using var check = CreateContext();
        var building = await check.Buildings.Include(b => b.OperatingHours).SingleAsync();
        Assert.Equal([1, 2, 3, 4, 5], building.OperatingHours.Select(h => (int)h.DayOfWeek).Order());
        Assert.All(building.OperatingHours, h => Assert.Equal(new TimeOnly(22, 0), h.ClosesAt));
    }

    [Fact]
    public async Task Carga_inicial_passa_os_usuarios_de_teste_antigos_para_o_dominio_da_ufrrj()
    {
        await RunSeedAsync();
        await using (var db = CreateContext())
            await db.Database.ExecuteSqlRawAsync("UPDATE Users SET Email = REPLACE(Email, '@saea.ufrrj.br', '@saea.local')");

        await RunSeedAsync();

        await using var check = CreateContext();
        Assert.Equal(["admin@saea.ufrrj.br", "aluno@saea.ufrrj.br", "gestor@saea.ufrrj.br"], await check.Users.OrderBy(u => u.Email).Select(u => u.Email).ToListAsync());
    }
}
