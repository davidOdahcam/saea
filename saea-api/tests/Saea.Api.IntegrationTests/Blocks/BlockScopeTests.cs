using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Blocks;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Blocks;

[Collection(nameof(ApiCollection))]
public class BlockScopeTests(SaeaApiFactory factory)
{
    private static async Task AssertNotManagedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ErrorCodes.BuildingNotManaged, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Theory]
    [InlineData(BlockTargetType.Building)]
    [InlineData(BlockTargetType.Room)]
    [InlineData(BlockTargetType.Desk)]
    public async Task Gestor_nao_bloqueia_nem_ve_a_previa_em_outro_edificio(BlockTargetType type)
    {
        var mine = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var targetId = type switch
        {
            BlockTargetType.Building => other.BuildingId,
            BlockTargetType.Room => other.CabinId,
            _ => other.ReservableDeskId
        };
        var client = await factory.CreateClientAsync(UserRole.Manager, mine.BuildingId);

        var preview = await client.PostAsJsonAsync("/api/manager/blocks/preview", new BlockScopeRequest(type, targetId, Weekday(8), Weekday(12)), HttpContentExtensions.JsonOptions);
        var create = await client.PostAsJsonAsync("/api/manager/blocks", new CreateBlockRequest(type, targetId, Weekday(8), Weekday(12), "Manutenção"), HttpContentExtensions.JsonOptions);

        await AssertNotManagedAsync(preview);
        await AssertNotManagedAsync(create);
        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Blocks
            .AnyAsync(b => b.BuildingId == targetId || b.RoomId == targetId || b.DeskId == targetId));
    }

    [Fact]
    public async Task Gestor_so_ve_e_so_mexe_nos_bloqueios_do_seu_edificio()
    {
        var mine = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var here = await factory.CreateBlockAsync(BlockTargetType.Room, mine.CabinId, WeekdayRange(10));
        var there = await factory.CreateBlockAsync(BlockTargetType.Desk, other.ReservableDeskId, WeekdayRange(10));
        var client = await factory.CreateClientAsync(UserRole.Manager, mine.BuildingId);

        var list = await (await client.GetAsync("/api/manager/blocks?includeExpired=true")).Content.ReadJsonAsync<List<BlockResponse>>();

        Assert.Equal([here.Id], list.Select(b => b.Id));
        await AssertNotManagedAsync(await client.GetAsync($"/api/manager/blocks/{there.Id}/affected-reservations"));
        await AssertNotManagedAsync(await client.PostAsync($"/api/manager/blocks/{there.Id}/affected-reservations/resolve", null));
        await AssertNotManagedAsync(await client.PostAsync($"/api/manager/blocks/{there.Id}/end", null));
        using var scope = factory.Services.CreateScope();
        Assert.Null((await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Blocks.AsNoTracking().SingleAsync(b => b.Id == there.Id)).EndedAt);
    }

    [Fact]
    public async Task Administrador_ve_e_encerra_bloqueios_de_qualquer_edificio()
    {
        var first = await factory.CreateStructureAsync();
        var second = await factory.CreateStructureAsync();
        var inFirst = await factory.CreateBlockAsync(BlockTargetType.Building, first.BuildingId, WeekdayRange(10));
        var inSecond = await factory.CreateBlockAsync(BlockTargetType.Room, second.CabinId, WeekdayRange(10));
        var client = await factory.CreateClientAsync(UserRole.Admin);

        var list = await (await client.GetAsync("/api/manager/blocks")).Content.ReadJsonAsync<List<BlockResponse>>();
        var end = await client.PostAsync($"/api/manager/blocks/{inSecond.Id}/end", null);

        Assert.Contains(list, b => b.Id == inFirst.Id);
        Assert.Contains(list, b => b.Id == inSecond.Id);
        Assert.Equal(HttpStatusCode.OK, end.StatusCode);
    }
}
