using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Moderation;

[Collection(nameof(ApiCollection))]
public class RevokeReservationTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> RevokeAsync(HttpClient client, Guid id, string reason)
        => client.PostAsJsonAsync($"/api/manager/reservations/{id}/revoke", new DecisionRequest(reason), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Gestor_revoga_a_aprovada_e_o_horario_fica_livre()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);

        var response = await RevokeAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), approved.Id, "Sala reservada para a semana de provas");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ReservationStatus.Revoked, (await response.Content.ReadJsonAsync<ManagedReservationResponse>()).Status);

        var mine = Assert.Single(await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>());
        Assert.Equal((ReservationStatus.Revoked, "Sala reservada para a semana de provas"), (mine.Status, mine.DecisionReason));

        var other = await (await factory.CreateClientAsync()).PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
    }

    [Fact]
    public async Task Pedido_pendente_nao_e_revogado()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await RevokeAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), pending.Id, "Motivo");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Membro_nao_revoga_reservas()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10), approved: true);

        var response = await RevokeAsync(factory.CreateClientFor(member), approved.Id, "Motivo");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
