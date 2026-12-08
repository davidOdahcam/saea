using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Blocks;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Blocks;

[Collection(nameof(ApiCollection))]
public class CreateBlockTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, BlockTargetType type, Guid targetId, DateTime start, DateTime end, string reason = "Manutenção do ar-condicionado")
        => client.PostAsJsonAsync("/api/manager/blocks", new CreateBlockRequest(type, targetId, start, end, reason), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Gestor_bloqueia_uma_mesa_e_recebe_o_bloqueio_com_os_nomes()
    {
        var structure = await factory.CreateStructureAsync();
        var manager = await factory.CreateUserAsync(UserRole.Manager, buildingId: structure.BuildingId);

        var response = await CreateAsync(factory.CreateClientFor(manager), BlockTargetType.Desk, structure.ReservableDeskId, Weekday(8), Weekday(12));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var block = await response.Content.ReadJsonAsync<BlockResponse>();
        Assert.Equal((BlockTargetType.Desk, structure.ReservableDeskId), (block.TargetType, block.TargetId));
        Assert.Equal(($"DESK-{structure.BuildingCode}-00001", "Sala de leitura", "Andar de teste"), (block.TargetExternalId, block.RoomName, block.FloorName));
        Assert.Equal((structure.BuildingId, structure.BuildingCode), (block.BuildingId, block.BuildingCode));
        Assert.Equal((Weekday(8), Weekday(12)), (block.Start, block.End));
        Assert.True(block.Active);
        Assert.Equal(manager.FullName, block.CreatedByName);
    }

    [Theory]
    [InlineData(BlockTargetType.Building)]
    [InlineData(BlockTargetType.Room)]
    public async Task Edificio_e_sala_tambem_podem_ser_bloqueados(BlockTargetType type)
    {
        var structure = await factory.CreateStructureAsync();
        var targetId = type == BlockTargetType.Building ? structure.BuildingId : structure.CabinId;

        var response = await CreateAsync(await factory.CreateClientAsync(UserRole.Admin), type, targetId, Weekday(8), Weekday(18));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var block = await response.Content.ReadJsonAsync<BlockResponse>();
        Assert.Equal(type == BlockTargetType.Building ? $"Edifício {structure.BuildingCode}" : "Cabine de estudo", block.TargetName);
        Assert.Equal(type == BlockTargetType.Building ? null : "Andar de teste", block.FloorName);
    }

    [Fact]
    public async Task Alvo_inexistente_ou_de_outro_tipo_nao_e_encontrado()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var response = await CreateAsync(client, BlockTargetType.Room, structure.ReservableDeskId, Weekday(8), Weekday(12));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.BlockTargetNotFound, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Periodo_invalido_ou_passado_e_recusado()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var inverted = await CreateAsync(client, BlockTargetType.Room, structure.CabinId, Weekday(12), Weekday(8));
        var past = await CreateAsync(client, BlockTargetType.Room, structure.CabinId, DateTime.UtcNow.AddHours(-3), DateTime.UtcNow.AddHours(-1));
        var noReason = await CreateAsync(client, BlockTargetType.Room, structure.CabinId, Weekday(8), Weekday(12), " ");

        Assert.Equal(HttpStatusCode.BadRequest, inverted.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, past.StatusCode);
        Assert.Equal(ErrorCodes.BlockInvalidData, (await past.Content.ReadJsonAsync<ErrorResponse>()).Code);
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal(["Informe o motivo do bloqueio."], (await noReason.Content.ReadJsonAsync<ErrorResponse>()).Errors!["reason"]);
    }

    [Fact]
    public async Task Membro_nao_cria_bloqueios()
    {
        var structure = await factory.CreateStructureAsync();

        var response = await CreateAsync(await factory.CreateClientAsync(), BlockTargetType.Room, structure.CabinId, Weekday(8), Weekday(12));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
