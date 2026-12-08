using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Moderation;

[Collection(nameof(ApiCollection))]
public class RejectReservationTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> RejectAsync(HttpClient client, Guid id, string reason)
        => client.PostAsJsonAsync($"/api/manager/reservations/{id}/reject", new DecisionRequest(reason), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Gestor_rejeita_com_motivo_e_o_autor_ve_o_motivo()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await RejectAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), pending.Id, "Mesa em manutenção");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ReservationStatus.Rejected, (await response.Content.ReadJsonAsync<ManagedReservationResponse>()).Status);

        var mine = Assert.Single(await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>());
        Assert.Equal((ReservationStatus.Rejected, "Mesa em manutenção"), (mine.Status, mine.DecisionReason));
        Assert.False(mine.CanCancel);
    }

    [Fact]
    public async Task Rejeicao_sem_motivo_e_recusada_com_o_campo_indicado()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await RejectAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), pending.Id, " ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.Equal(["Informe o motivo."], error.Errors!["reason"]);
    }

    [Fact]
    public async Task Rejeitar_libera_o_horario_para_outros_pedidos()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10));
        await RejectAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), pending.Id, "Sala reservada para evento");

        var other = await (await factory.CreateClientAsync()).PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
    }
}
