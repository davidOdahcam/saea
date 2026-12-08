using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Reservations;

[Collection(nameof(ApiCollection))]
public class CancelReservationTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> CancelAsync(HttpClient client, Guid id)
        => client.PostAsync($"/api/reservations/{id}/cancel", content: null);

    [Fact]
    public async Task Autor_cancela_a_reserva_e_o_horario_fica_livre()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();
        var created = await (await client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions)).Content.ReadJsonAsync<ReservationResponse>();

        var response = await CancelAsync(client, created.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cancelled = await response.Content.ReadJsonAsync<ReservationResponse>();
        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.False(cancelled.CanCancel);

        var other = await factory.CreateClientAsync();
        var again = await other.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    [Fact]
    public async Task Aprovada_dentro_do_prazo_de_duas_horas_nao_pode_ser_cancelada()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var soon = await factory.CreateReservationAsync(user.Id, ResourceType.Desk, structure.ReservableDeskId,
            TimeRange.FromDuration(DateTime.UtcNow.AddHours(1), 60), approved: true);

        var response = await CancelAsync(factory.CreateClientFor(user), soon.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.Equal(ErrorCodes.ReservationCancelDeadline, error.Code);
        Assert.Equal("Reservas aprovadas só podem ser canceladas até 2 horas antes do início.", error.Detail);
    }

    [Fact]
    public async Task Reserva_de_outra_pessoa_nao_pode_ser_cancelada()
    {
        var structure = await factory.CreateStructureAsync();
        var owner = await factory.CreateUserAsync();
        var reservation = await factory.CreateReservationAsync(owner.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await CancelAsync(await factory.CreateClientAsync(), reservation.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationNotOwner, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Reserva_inexistente_nao_e_encontrada()
    {
        var response = await CancelAsync(await factory.CreateClientAsync(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationNotFound, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }
}
