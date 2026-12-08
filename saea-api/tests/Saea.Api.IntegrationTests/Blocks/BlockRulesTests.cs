using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Blocks;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Blocks;

[Collection(nameof(ApiCollection))]
public class BlockRulesTests(SaeaApiFactory factory)
{
    public static TheoryData<string, string> Endpoints => new()
    {
        { "GET", "/api/manager/blocks" },
        { "POST", "/api/manager/blocks" },
        { "POST", "/api/manager/blocks/preview" },
        { "POST", "/api/manager/blocks/{id}/end" },
        { "GET", "/api/manager/blocks/{id}/affected-reservations" },
        { "POST", "/api/manager/blocks/{id}/affected-reservations/resolve" }
    };

    private static async Task<FloorAvailabilityResponse> AvailabilityAsync(HttpClient client, TestStructure structure, DateTime start)
        => await (await client.PostAsJsonAsync($"/api/buildings/{structure.BuildingId}/floors/{structure.FloorId}/availability",
            new AvailabilityRequest(start, 60), HttpContentExtensions.JsonOptions)).Content.ReadJsonAsync<FloorAvailabilityResponse>();

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Membro_nao_tem_acesso_aos_bloqueios(string method, string url)
    {
        var client = await factory.CreateClientAsync();
        var path = url.Replace("{id}", Guid.NewGuid().ToString());
        var body = new BlockScopeRequest(BlockTargetType.Building, Guid.NewGuid(), Weekday(8), Weekday(9));

        var response = method == "GET" ? await client.GetAsync(path) : await client.PostAsJsonAsync(path, body, HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Bloqueios_exigem_sessao(string method, string url)
    {
        var client = factory.CreateClient();
        var path = url.Replace("{id}", Guid.NewGuid().ToString());

        var response = method == "GET" ? await client.GetAsync(path) : await client.PostAsync(path, null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Bloqueio_do_edificio_atinge_todas_as_unidades_do_andar()
    {
        var structure = await factory.CreateStructureAsync();
        await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, WeekdayRange(8, durationMinutes: 720));

        var availability = await AvailabilityAsync(await factory.CreateClientAsync(), structure, Weekday(10));

        Assert.Equal(3, availability.Resources.Count);
        Assert.All(availability.Resources, r => Assert.Equal(UnavailableReason.Blocked, r.Reason));
    }

    [Fact]
    public async Task Bloqueio_de_mesa_atinge_somente_ela()
    {
        var structure = await factory.CreateStructureAsync();
        await factory.CreateBlockAsync(BlockTargetType.Desk, structure.ReservableDeskId, WeekdayRange(8, durationMinutes: 720));

        var availability = await AvailabilityAsync(await factory.CreateClientAsync(), structure, Weekday(10));

        Assert.Equal(
            [(structure.ReservableDeskId, false), (structure.OtherReservableDeskId, true), (structure.CabinId, true)],
            availability.Resources.Select(r => (r.Id, r.Available)));
    }

    [Fact]
    public async Task Bloqueio_que_termina_quando_a_reserva_comeca_nao_a_impede()
    {
        var structure = await factory.CreateStructureAsync();
        await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, TimeRange.FromDuration(Weekday(8), 120));
        var client = await factory.CreateClientAsync();

        var at10 = await client.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);
        var at930 = await (await factory.CreateClientAsync()).PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(9, 30), 60, null), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.Created, at10.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, at930.StatusCode);
    }

    [Fact]
    public async Task Pedido_pendente_em_periodo_bloqueado_nao_e_aprovado()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, WeekdayRange(8, durationMinutes: 720), "Biblioteca fechada");

        var response = await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).PostAsync($"/api/manager/reservations/{pending.Id}/approve", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationBlocked, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }
}
