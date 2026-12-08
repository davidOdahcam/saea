using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Reservations;

[Collection(nameof(ApiCollection))]
public class AvailabilityTests(SaeaApiFactory factory)
{
    private static string Url(TestStructure structure) => $"/api/buildings/{structure.BuildingId}/floors/{structure.FloorId}/availability";

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string url, DateTime start, int durationMinutes = 60)
        => client.PostAsJsonAsync(url, new AvailabilityRequest(start, durationMinutes), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Indica_as_unidades_reservaveis_livres_e_ocupadas_no_periodo()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        await factory.CreateReservationAsync(user.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10), approved: true);
        await factory.CreateReservationAsync(user.Id, ResourceType.Room, structure.CabinId, WeekdayRange(11));
        var client = factory.CreateClientFor(user);

        var response = await PostAsync(client, Url(structure), Weekday(10, 30));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var availability = await response.Content.ReadJsonAsync<FloorAvailabilityResponse>();
        Assert.Equal(Weekday(10, 30), availability.Start);
        Assert.Equal(Weekday(11, 30), availability.End);
        Assert.Equal(
            [(structure.ReservableDeskId, false), (structure.OtherReservableDeskId, true), (structure.CabinId, false)],
            availability.Resources.Select(r => (r.Id, r.Available)));
        Assert.All(availability.Resources.Where(r => r.Type == ResourceType.Desk), r => Assert.Equal(structure.ReadingRoomId, r.RoomId));
    }

    [Fact]
    public async Task Informa_a_capacidade_das_salas_e_nao_a_das_mesas()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var availability = await (await PostAsync(client, Url(structure), Weekday(10))).Content.ReadJsonAsync<FloorAvailabilityResponse>();

        Assert.Equal(4, availability.Resources.Single(r => r.Id == structure.CabinId).Capacity);
        Assert.All(availability.Resources.Where(r => r.Type == ResourceType.Desk), r => Assert.Null(r.Capacity));
    }

    [Fact]
    public async Task Reserva_solicitada_e_cancelada_altera_a_disponibilidade()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();
        async Task<bool> CabinAvailableAsync()
        {
            var availability = await (await PostAsync(client, Url(structure), Weekday(15))).Content.ReadJsonAsync<FloorAvailabilityResponse>();
            return availability.Resources.Single(r => r.Id == structure.CabinId).Available;
        }

        Assert.True(await CabinAvailableAsync());

        var created = await (await client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(15), 60, null), HttpContentExtensions.JsonOptions)).Content.ReadJsonAsync<ReservationResponse>();
        Assert.False(await CabinAvailableAsync());

        await client.PostAsync($"/api/reservations/{created.Id}/cancel", content: null);
        Assert.True(await CabinAvailableAsync());
    }

    [Fact]
    public async Task Recurso_bloqueado_aparece_indisponivel_e_nao_aceita_reserva()
    {
        var structure = await factory.CreateStructureAsync();
        await factory.CreateBlockAsync(BlockTargetType.Room, structure.ReadingRoomId, WeekdayRange(8, durationMinutes: 600), "Inventário do acervo");
        var client = await factory.CreateClientAsync();

        var availability = await (await PostAsync(client, Url(structure), Weekday(10))).Content.ReadJsonAsync<FloorAvailabilityResponse>();
        var created = await client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Desk, structure.ReservableDeskId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);

        Assert.Equal(UnavailableReason.Blocked, availability.Resources.Single(r => r.Id == structure.ReservableDeskId).Reason);
        Assert.True(availability.Resources.Single(r => r.Id == structure.CabinId).Available);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, created.StatusCode);
        Assert.Equal(ErrorCodes.ReservationBlocked, (await created.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Datas_da_resposta_trafegam_em_utc()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var json = await (await PostAsync(client, Url(structure), Weekday(10))).Content.ReadAsStringAsync();

        Assert.Contains($"\"start\":\"{Weekday(10):yyyy-MM-ddTHH:mm:ss}Z\"", json);
    }

    [Fact]
    public async Task Periodo_fora_do_funcionamento_e_recusado_com_o_motivo()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var response = await PostAsync(client, Url(structure), Weekday(19, 30));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.Equal(ErrorCodes.ReservationOutsideHours, error.Code);
        Assert.Equal("A reserva deve ficar dentro do horário de funcionamento do dia, das 08:00 às 20:00.", error.Detail);
    }

    [Fact]
    public async Task Duracao_nao_positiva_e_erro_de_validacao()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var response = await PostAsync(client, Url(structure), Weekday(10), durationMinutes: 0);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.True(error.Errors!.ContainsKey("durationMinutes"));
    }

    [Fact]
    public async Task Andar_de_outro_edificio_nao_e_encontrado()
    {
        var structure = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var response = await PostAsync(client, $"/api/buildings/{structure.BuildingId}/floors/{other.FloorId}/availability", Weekday(10));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.FloorNotFound, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Consulta_exige_autenticacao()
    {
        var structure = await factory.CreateStructureAsync();

        var response = await PostAsync(factory.CreateClient(), Url(structure), Weekday(10));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
