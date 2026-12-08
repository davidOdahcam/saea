using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Blocks;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Blocks;

[Collection(nameof(ApiCollection))]
public class ListBlocksTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Lista_os_bloqueios_que_valem_com_alvo_e_edificio_em_ordem_de_inicio()
    {
        var structure = await factory.CreateStructureAsync();
        var later = await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(14), "Limpeza");
        var sooner = await factory.CreateBlockAsync(BlockTargetType.Desk, structure.ReservableDeskId, WeekdayRange(9), "Troca de cadeira");
        var expired = await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, TimeRange.FromDuration(DateTime.UtcNow.AddHours(-5), 120), "Dedetização");
        var client = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var list = await (await client.GetAsync("/api/manager/blocks")).Content.ReadJsonAsync<List<BlockResponse>>();

        var mine = list.Where(b => b.BuildingId == structure.BuildingId).ToList();
        Assert.Equal([sooner.Id, later.Id], mine.Select(b => b.Id));
        Assert.All(mine, b => Assert.True(b.Active));
        Assert.Equal(("Cabine de estudo", "Limpeza"), (mine[1].TargetName, mine[1].Reason));
        Assert.DoesNotContain(list, b => b.Id == expired.Id);
    }

    [Fact]
    public async Task Inclui_os_expirados_quando_pedido()
    {
        var structure = await factory.CreateStructureAsync();
        var active = await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(14));
        var expired = await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, TimeRange.FromDuration(DateTime.UtcNow.AddHours(-5), 120), "Dedetização");
        var client = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var list = await (await client.GetAsync("/api/manager/blocks?includeExpired=true")).Content.ReadJsonAsync<List<BlockResponse>>();

        var mine = list.Where(b => b.BuildingId == structure.BuildingId).ToList();
        Assert.Equal([active.Id, expired.Id], mine.Select(b => b.Id));
        Assert.False(mine[1].Active);
        Assert.Equal($"Edifício {structure.BuildingCode}", mine[1].TargetName);
    }

    [Fact]
    public async Task Membro_nao_ve_os_bloqueios()
    {
        var response = await (await factory.CreateClientAsync()).GetAsync("/api/manager/blocks");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
