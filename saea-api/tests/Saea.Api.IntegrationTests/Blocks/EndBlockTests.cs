using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Blocks;
using Saea.Application.Reservations;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Blocks;

[Collection(nameof(ApiCollection))]
public class EndBlockTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Encerrar_libera_os_recursos_para_reserva()
    {
        var structure = await factory.CreateStructureAsync();
        var block = await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(8, durationMinutes: 600));
        var manager = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var response = await manager.PostAsync($"/api/manager/blocks/{block.Id}/end", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ended = await response.Content.ReadJsonAsync<BlockResponse>();
        Assert.False(ended.Active);
        Assert.NotNull(ended.EndedAt);
        Assert.Equal(ended.EndedAt, ended.End);

        var reservation = await (await factory.CreateClientAsync()).PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Room, structure.CabinId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);
        Assert.Equal(HttpStatusCode.Created, reservation.StatusCode);
    }

    [Fact]
    public async Task Bloqueio_ja_encerrado_nao_e_encerrado_de_novo()
    {
        var structure = await factory.CreateStructureAsync();
        var block = await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(10));
        var manager = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);
        await manager.PostAsync($"/api/manager/blocks/{block.Id}/end", null);

        var again = await manager.PostAsync($"/api/manager/blocks/{block.Id}/end", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, again.StatusCode);
        Assert.Equal(ErrorCodes.BlockAlreadyEnded, (await again.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Bloqueio_inexistente_nao_e_encontrado()
    {
        var response = await (await factory.CreateClientAsync(UserRole.Manager)).PostAsync($"/api/manager/blocks/{Guid.NewGuid()}/end", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.BlockNotFound, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }
}
