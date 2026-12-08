using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Moderation;

[Collection(nameof(ApiCollection))]
public class ApproveReservationTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> ApproveAsync(HttpClient client, Guid id)
        => client.PostAsync($"/api/manager/reservations/{id}/approve", content: null);

    [Fact]
    public async Task Gestor_aprova_o_pedido_e_o_autor_ve_a_reserva_aprovada()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var manager = await factory.CreateUserAsync(UserRole.Manager, buildingId: structure.BuildingId);
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await ApproveAsync(factory.CreateClientFor(manager), pending.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var approved = await response.Content.ReadJsonAsync<ManagedReservationResponse>();
        Assert.Equal(ReservationStatus.Approved, approved.Status);
        Assert.NotNull(approved.DecidedAt);

        var mine = await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>();
        Assert.Equal(ReservationStatus.Approved, Assert.Single(mine).Status);
    }

    [Fact]
    public async Task Pedido_cujo_inicio_passou_esta_expirado_e_nao_pode_ser_aprovado()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var expired = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, TimeRange.FromDuration(DateTime.UtcNow.AddMinutes(-30), 60));

        var response = await ApproveAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), expired.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationExpired, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Reserva_ja_decidida_nao_e_aprovada_de_novo()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);

        var response = await ApproveAsync(await factory.CreateClientAsync(UserRole.Admin), approved.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Membro_nao_aprova_reservas()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await ApproveAsync(factory.CreateClientFor(member), pending.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
