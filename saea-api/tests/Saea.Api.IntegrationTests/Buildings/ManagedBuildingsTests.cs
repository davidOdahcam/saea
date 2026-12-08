using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Buildings;
using Saea.Domain.Enums;

namespace Saea.Api.IntegrationTests.Buildings;

[Collection(nameof(ApiCollection))]
public class ManagedBuildingsTests(SaeaApiFactory factory)
{
    private const string Url = "/api/manager/buildings";

    [Fact]
    public async Task Gestor_ve_so_o_edificio_a_que_esta_vinculado_com_a_politica_e_o_horario()
    {
        var structure = await factory.CreateStructureAsync();
        await factory.CreateStructureAsync();

        var buildings = await (await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).GetAsync(Url)).Content.ReadJsonAsync<List<BuildingResponse>>();

        var building = Assert.Single(buildings);
        Assert.Equal((structure.BuildingId, structure.BuildingCode), (building.Id, building.Code));
        Assert.Equal(30, building.Policy.SlotMinutes);
        Assert.Equal(6, building.OperatingHours.Count);
    }

    [Fact]
    public async Task Administrador_ve_todos_os_edificios()
    {
        var first = await factory.CreateStructureAsync();
        var second = await factory.CreateStructureAsync();

        var buildings = await (await (await factory.CreateClientAsync(UserRole.Admin)).GetAsync(Url)).Content.ReadJsonAsync<List<BuildingResponse>>();

        Assert.Contains(buildings, b => b.Id == first.BuildingId);
        Assert.Contains(buildings, b => b.Id == second.BuildingId);
    }

    [Fact]
    public async Task Membro_nao_acessa_os_edificios_da_gestao()
    {
        var response = await (await factory.CreateClientAsync()).GetAsync(Url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
