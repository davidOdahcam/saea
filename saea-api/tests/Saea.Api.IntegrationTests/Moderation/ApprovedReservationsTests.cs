using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Moderation;

[Collection(nameof(ApiCollection))]
public class ApprovedReservationsTests(SaeaApiFactory factory)
{
    private static string Iso(DateTime value) => value.ToString("yyyy-MM-ddTHH:mm:ssZ");

    [Fact]
    public async Task Lista_as_aprovadas_que_nao_terminaram_com_o_autor()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        var finished = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.OtherReservableDeskId,
            TimeRange.FromDuration(DateTime.UtcNow.AddHours(-3), 60), approved: true);

        var list = await (await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).GetAsync("/api/manager/reservations")).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        var item = Assert.Single(list, r => r.Id == approved.Id);
        Assert.Equal((ReservationStatus.Approved, member.Email), (item.Status, item.UserEmail));
        Assert.DoesNotContain(list, r => r.Id == pending.Id || r.Id == finished.Id);
    }

    [Fact]
    public async Task Gestor_ve_so_as_aprovadas_do_seu_edificio()
    {
        var mine = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var here = await factory.CreateReservationAsync(member.Id, ResourceType.Room, mine.CabinId, WeekdayRange(10), approved: true);
        await factory.CreateReservationAsync(member.Id, ResourceType.Room, other.CabinId, WeekdayRange(10), approved: true);

        var list = await (await (await factory.CreateClientAsync(UserRole.Manager, mine.BuildingId)).GetAsync("/api/manager/reservations")).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Equal([here.Id], list.Select(r => r.Id));
    }

    [Fact]
    public async Task Filtra_pelo_periodo_informado()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var first = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);
        var second = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(15), approved: true);
        var client = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var morning = await (await client.GetAsync($"/api/manager/reservations?from={Iso(Weekday(9))}&to={Iso(Weekday(12))}")).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Contains(morning, r => r.Id == first.Id);
        Assert.DoesNotContain(morning, r => r.Id == second.Id);
    }

    [Fact]
    public async Task Periodo_invertido_e_recusado()
    {
        var response = await (await factory.CreateClientAsync(UserRole.Manager)).GetAsync($"/api/manager/reservations?from={Iso(Weekday(12))}&to={Iso(Weekday(9))}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Membro_nao_ve_as_reservas_aprovadas_de_todos()
    {
        var response = await (await factory.CreateClientAsync()).GetAsync("/api/manager/reservations");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
