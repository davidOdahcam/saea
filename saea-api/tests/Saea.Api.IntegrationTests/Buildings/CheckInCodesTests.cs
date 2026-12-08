using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Buildings;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Buildings;

[Collection(nameof(ApiCollection))]
public class CheckInCodesTests(SaeaApiFactory factory)
{
    private static string Url(TestStructure structure) => $"/api/manager/buildings/{structure.BuildingId}/floors/{structure.FloorId}/check-in-codes";

    [Fact]
    public async Task Gestor_lista_os_codigos_das_unidades_reservaveis_do_andar()
    {
        var structure = await factory.CreateStructureAsync();
        var manager = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var codes = await (await manager.GetAsync(Url(structure))).Content.ReadJsonAsync<List<CheckInCodeResponse>>();

        Assert.Equal([structure.CabinId, structure.ReservableDeskId, structure.OtherReservableDeskId], codes.Select(c => c.Id));
        Assert.Equal([ResourceType.Room, ResourceType.Desk, ResourceType.Desk], codes.Select(c => c.Type));
        Assert.Equal("Sala de leitura", codes[1].RoomName);
        Assert.All(codes, c => Assert.Matches("^[0-9a-f]{32}$", c.Code));
        Assert.Equal(await factory.CheckInCodeAsync(ResourceType.Desk, structure.ReservableDeskId), codes[1].Code);
    }

    [Fact]
    public async Task Gestor_nao_ve_os_codigos_de_outro_edificio()
    {
        var structure = await factory.CreateStructureAsync();
        var manager = await factory.CreateClientAsync(UserRole.Manager);

        var response = await manager.GetAsync(Url(structure));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.BuildingNotManaged, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Membro_nao_ve_os_codigos()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync(Url(structure))).StatusCode);
    }

    [Fact]
    public async Task Andar_de_outro_edificio_nao_e_encontrado()
    {
        var structure = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var manager = await factory.CreateClientAsync(UserRole.Admin);

        var response = await manager.GetAsync($"/api/manager/buildings/{structure.BuildingId}/floors/{other.FloorId}/check-in-codes");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
