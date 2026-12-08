using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Reservations;

[Collection(nameof(ApiCollection))]
public class CheckInTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> CheckInAsync(HttpClient client, string code)
        => client.PostAsJsonAsync("/api/reservations/check-in", new CheckInRequest(code), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Check_in_pelo_codigo_do_recurso_deixa_a_reserva_em_andamento()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var reservation = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId,
            TimeRange.FromDuration(DateTime.UtcNow.AddMinutes(5), 60), approved: true);
        var client = factory.CreateClientFor(member);

        var response = await CheckInAsync(client, await factory.CheckInCodeAsync(ResourceType.Desk, structure.ReservableDeskId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var checkedIn = await response.Content.ReadJsonAsync<ReservationResponse>();
        Assert.Equal(reservation.Id, checkedIn.Id);
        Assert.Equal(ReservationStatus.InProgress, checkedIn.Status);
        Assert.NotNull(checkedIn.CheckedInAt);

        var mine = await (await client.GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>();
        Assert.Equal(ReservationStatus.InProgress, Assert.Single(mine).Status);
    }

    [Fact]
    public async Task Codigo_desconhecido_ou_sem_reserva_do_usuario_e_recusado()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var unknown = await CheckInAsync(client, "0123456789abcdef0123456789abcdef");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(ErrorCodes.CheckInCodeNotFound, (await unknown.Content.ReadJsonAsync<ErrorResponse>()).Code);

        var noReservation = await CheckInAsync(client, await factory.CheckInCodeAsync(ResourceType.Room, structure.CabinId));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noReservation.StatusCode);
        Assert.Equal(ErrorCodes.CheckInNoReservation, (await noReservation.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Fora_da_janela_o_check_in_e_recusado_com_o_horario()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId,
            TimeRange.FromDuration(DateTime.UtcNow.AddHours(3), 60), approved: true);

        var response = await CheckInAsync(factory.CreateClientFor(member), await factory.CheckInCodeAsync(ResourceType.Room, structure.CabinId));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.Equal(ErrorCodes.CheckInNotOpen, error.Code);
        Assert.StartsWith("O check-in desta reserva abre às ", error.Detail);
    }

    [Fact]
    public async Task Apenas_membros_fazem_check_in()
    {
        var structure = await factory.CreateStructureAsync();
        var manager = await factory.CreateClientAsync(UserRole.Manager);

        var response = await CheckInAsync(manager, await factory.CheckInCodeAsync(ResourceType.Room, structure.CabinId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
