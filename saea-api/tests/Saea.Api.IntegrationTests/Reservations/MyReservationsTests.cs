using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Reservations;

[Collection(nameof(ApiCollection))]
public class MyReservationsTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Lista_as_reservas_do_usuario_com_recurso_edificio_e_situacao_atual()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        var approved = await factory.CreateReservationAsync(user.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);
        var rejected = await factory.CreateReservationAsync(user.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(14, daysAhead: 3));
        var expired = await factory.CreateReservationAsync(user.Id, ResourceType.Desk, structure.OtherReservableDeskId,
            TimeRange.FromDuration(DateTime.UtcNow.AddHours(-2), 60));
        await factory.CreateReservationAsync((await factory.CreateUserAsync()).Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
            var tracked = await db.Reservations.SingleAsync(r => r.Id == rejected.Id);
            tracked.Reject(manager.Id, "Mesa em manutenção", DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        var mine = await (await factory.CreateClientFor(user).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>();

        Assert.Equal([rejected.Id, approved.Id, expired.Id], mine.Select(r => r.Id));
        Assert.Equal([ReservationStatus.Rejected, ReservationStatus.Approved, ReservationStatus.Expired], mine.Select(r => r.Status));
        Assert.Equal("Mesa em manutenção", mine[0].DecisionReason);
        Assert.NotNull(mine[0].DecidedAt);
        Assert.Equal(("Cabine de estudo", "Cabine de estudo", "Andar de teste"), (mine[1].ResourceName, mine[1].RoomName, mine[1].FloorName));
        Assert.Equal((structure.BuildingId, structure.BuildingCode), (mine[1].BuildingId, mine[1].BuildingCode));
        Assert.True(mine[1].CanCancel);
        Assert.Equal(($"DESK-{structure.BuildingCode}-00002", "Sala de leitura"), (mine[2].ResourceExternalId, mine[2].RoomName));
        Assert.False(mine[2].CanCancel);
    }

    [Fact]
    public async Task Usuario_sem_reservas_recebe_lista_vazia()
    {
        var response = await (await factory.CreateClientAsync()).GetAsync("/api/reservations/mine");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await response.Content.ReadJsonAsync<List<ReservationResponse>>());
    }

    [Fact]
    public async Task Gestor_nao_tem_lista_de_reservas_proprias()
    {
        var response = await (await factory.CreateClientAsync(UserRole.Manager)).GetAsync("/api/reservations/mine");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
