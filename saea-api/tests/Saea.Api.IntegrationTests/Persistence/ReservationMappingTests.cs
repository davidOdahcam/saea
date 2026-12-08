using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class ReservationMappingTests(SaeaApiFactory factory)
{
    private static readonly DateTime Start = new(2026, 11, 3, 13, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Reserva_e_gravada_e_lida_com_o_periodo_em_utc()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var reservation = Reservation.ForDesk(user.Id, structure.ReservableDeskId, TimeRange.FromDuration(Start, 90), "Estudo em grupo");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
            db.Reservations.Add(reservation);
            await db.SaveChangesAsync();
        }

        using var readScope = factory.Services.CreateScope();
        var saved = await readScope.ServiceProvider.GetRequiredService<SaeaDbContext>()
            .Reservations.AsNoTracking().SingleAsync(r => r.Id == reservation.Id);
        Assert.Equal(ResourceType.Desk, saved.ResourceType);
        Assert.Equal(structure.ReservableDeskId, saved.DeskId);
        Assert.Null(saved.RoomId);
        Assert.Equal(TimeRange.FromDuration(Start, 90), saved.Period);
        Assert.Equal(DateTimeKind.Utc, saved.Period.Start.Kind);
        Assert.Equal(ReservationStatus.Pending, saved.Status);
        Assert.Equal("Estudo em grupo", saved.Notes);
    }

    [Fact]
    public async Task Banco_recusa_reserva_com_recurso_incoerente_com_o_tipo()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();

        var ex = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Reservations (Id, UserId, ResourceType, RoomId, DeskId, StartsAt, EndsAt, Status, CreatedAt)
            VALUES ({Guid.NewGuid()}, {user.Id}, 2, {structure.CabinId}, NULL, {Start}, {Start.AddHours(1)}, 1, {Start})
            """));
        Assert.Contains("CK_Reservations_Resource", ex.Message);
    }

    [Fact]
    public async Task Recurso_com_reservas_nao_e_excluido_em_cascata()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        db.Reservations.Add(Reservation.ForRoom(user.Id, structure.CabinId, TimeRange.FromDuration(Start, 60)));
        await db.SaveChangesAsync();

        db.Buildings.Remove(await db.Buildings.SingleAsync(b => b.Id == structure.BuildingId));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
