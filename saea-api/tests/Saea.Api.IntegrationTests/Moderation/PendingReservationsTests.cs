using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Moderation;

[Collection(nameof(ApiCollection))]
public class PendingReservationsTests(SaeaApiFactory factory)
{
    private const string Url = "/api/manager/reservations/pending";

    [Theory]
    [InlineData(UserRole.Manager)]
    [InlineData(UserRole.Admin)]
    public async Task Gestor_e_administrador_veem_a_fila_com_o_autor_de_cada_pedido(UserRole role)
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(14), approved: true);

        var queue = await (await (await factory.CreateClientAsync(role, role == UserRole.Manager ? structure.BuildingId : null)).GetAsync(Url)).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        var item = Assert.Single(queue, r => r.Id == pending.Id);
        Assert.DoesNotContain(queue, r => r.Id == approved.Id);
        Assert.Equal(ReservationStatus.Pending, item.Status);
        Assert.Equal((member.Id, member.FullName, member.Email), (item.UserId, item.UserName, item.UserEmail));
        Assert.Equal((structure.BuildingCode, "Sala de leitura"), (item.BuildingCode, item.RoomName));
    }

    [Fact]
    public async Task Gestor_ve_so_a_fila_do_seu_edificio_e_o_administrador_a_de_todos()
    {
        var mine = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var here = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, mine.ReservableDeskId, WeekdayRange(10));
        var there = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, other.ReservableDeskId, WeekdayRange(10));

        var managerQueue = await (await (await factory.CreateClientAsync(UserRole.Manager, mine.BuildingId)).GetAsync(Url)).Content.ReadJsonAsync<List<ManagedReservationResponse>>();
        var adminQueue = await (await (await factory.CreateClientAsync(UserRole.Admin)).GetAsync(Url)).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Equal([here.Id], managerQueue.Select(r => r.Id));
        Assert.Contains(adminQueue, r => r.Id == here.Id);
        Assert.Contains(adminQueue, r => r.Id == there.Id);
    }

    [Fact]
    public async Task Fila_segue_a_ordem_dos_pedidos()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var first = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(15, daysAhead: 4));
        var second = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.OtherReservableDeskId, WeekdayRange(9));

        var queue = await (await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).GetAsync(Url)).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        var ids = queue.Select(r => r.Id).ToList();
        Assert.True(ids.IndexOf(first.Id) < ids.IndexOf(second.Id));
    }

    [Fact]
    public async Task Pendente_vencida_sai_da_fila_e_aparece_como_expirada_para_o_autor()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var expired = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, TimeRange.FromDuration(DateTime.UtcNow.AddMinutes(-15), 60));

        var queue = await (await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).GetAsync(Url)).Content.ReadJsonAsync<List<ManagedReservationResponse>>();
        var mine = await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>();

        Assert.DoesNotContain(queue, r => r.Id == expired.Id);
        Assert.Equal(ReservationStatus.Expired, Assert.Single(mine).Status);
    }

    [Fact]
    public async Task Membro_nao_acessa_a_fila_de_moderacao()
    {
        var response = await (await factory.CreateClientAsync()).GetAsync(Url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
