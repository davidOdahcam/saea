using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Buildings;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Buildings;

[Collection(nameof(ApiCollection))]
public class BuildingsTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Lista_edificios_com_politica_e_horario_de_funcionamento()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var buildings = await (await client.GetAsync("/api/buildings")).Content.ReadJsonAsync<List<BuildingResponse>>();

        var building = Assert.Single(buildings, b => b.Id == structure.BuildingId);
        Assert.Equal(structure.BuildingCode, building.Code);
        Assert.Equal(new ReservationPolicyResponse(30, 5, 30, 30, 120, 2, 120, 15, 15, 3, 30, 7), building.Policy);
        Assert.Equal(6, building.OperatingHours.Count);
        Assert.Equal(new OperatingHoursResponse(1, "08:00", "20:00"), building.OperatingHours[0]);
        Assert.DoesNotContain(building.OperatingHours, h => h.DayOfWeek == 0);
    }

    [Fact]
    public async Task Lista_os_andares_do_edificio()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var floors = await (await client.GetAsync($"/api/buildings/{structure.BuildingId}/floors")).Content.ReadJsonAsync<List<FloorResponse>>();

        var floor = Assert.Single(floors);
        Assert.Equal(new FloorResponse(structure.FloorId, $"{structure.BuildingCode}01", "Andar de teste", 1, "teste"), floor);
    }

    [Fact]
    public async Task Lista_salas_com_capacidade_e_mesas_do_andar()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var resources = await (await client.GetAsync($"/api/buildings/{structure.BuildingId}/floors/{structure.FloorId}/resources")).Content.ReadJsonAsync<FloorResourcesResponse>();

        Assert.Equal(structure.FloorId, resources.FloorId);
        Assert.Equal([$"ROOM-{structure.BuildingCode}C1", $"ROOM-{structure.BuildingCode}L1"], resources.Rooms.Select(r => r.ExternalId));

        var cabin = resources.Rooms[0];
        Assert.True(cabin.IsReservable);
        Assert.Equal(4, cabin.Capacity);
        Assert.False(Assert.Single(cabin.Desks).IsReservable);

        var reading = resources.Rooms[1];
        Assert.False(reading.IsReservable);
        Assert.Equal([true, true, false], reading.Desks.Select(d => d.IsReservable));
    }

    [Fact]
    public async Task Andar_de_outro_edificio_responde_404()
    {
        var structure = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();

        var response = await client.GetAsync($"/api/buildings/{structure.BuildingId}/floors/{other.FloorId}/resources");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("floor.not_found", (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Edificio_inexistente_responde_404()
    {
        var client = await factory.CreateClientAsync();

        var response = await client.GetAsync($"/api/buildings/{Guid.NewGuid()}/floors");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("building.not_found", (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Consulta_exige_autenticacao()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/buildings")).StatusCode);
}
