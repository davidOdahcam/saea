using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Blocks;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Blocks;

[Collection(nameof(ApiCollection))]
public class AffectedReservationsTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> PreviewAsync(HttpClient client, BlockTargetType type, Guid targetId, TimeRange period)
        => client.PostAsJsonAsync("/api/manager/blocks/preview", new BlockScopeRequest(type, targetId, period.Start, period.End), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Previa_da_sala_traz_as_reservas_ativas_dela_e_das_mesas_dela_no_periodo()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var other = await factory.CreateUserAsync();
        var approvedDesk = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10), approved: true);
        var pendingDesk = await factory.CreateReservationAsync(other.Id, ResourceType.Desk, structure.OtherReservableDeskId, WeekdayRange(11));
        await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10));
        await factory.CreateReservationAsync(other.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(15));

        var affected = await (await PreviewAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), BlockTargetType.Room, structure.ReadingRoomId, WeekdayRange(9, durationMinutes: 240)))
            .Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Equal([approvedDesk.Id, pendingDesk.Id], affected.Select(r => r.Id));
        Assert.Equal([ReservationStatus.Approved, ReservationStatus.Pending], affected.Select(r => r.Status));
    }

    [Fact]
    public async Task Previa_do_edificio_traz_as_reservas_de_todas_as_salas_e_mesas()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var cabin = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10));
        var desk = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(12), approved: true);

        var affected = await (await PreviewAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), BlockTargetType.Building, structure.BuildingId, WeekdayRange(8, durationMinutes: 600)))
            .Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Equal([cabin.Id, desk.Id], affected.Select(r => r.Id));
    }

    [Fact]
    public async Task Tratar_as_afetadas_revoga_as_aprovadas_e_rejeita_as_pendentes_com_o_motivo_do_bloqueio()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var other = await factory.CreateUserAsync();
        await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10), approved: true);
        await factory.CreateReservationAsync(other.Id, ResourceType.Desk, structure.OtherReservableDeskId, WeekdayRange(10));
        var block = await factory.CreateBlockAsync(BlockTargetType.Room, structure.ReadingRoomId, WeekdayRange(8, durationMinutes: 600), "Inventário do acervo");
        var manager = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var before = await (await manager.GetAsync($"/api/manager/blocks/{block.Id}/affected-reservations")).Content.ReadJsonAsync<List<ManagedReservationResponse>>();
        var result = await (await manager.PostAsync($"/api/manager/blocks/{block.Id}/affected-reservations/resolve", null)).Content.ReadJsonAsync<AffectedReservationsResult>();
        var after = await (await manager.GetAsync($"/api/manager/blocks/{block.Id}/affected-reservations")).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Equal(2, before.Count);
        Assert.Equal(new AffectedReservationsResult(1, 1), result);
        Assert.Empty(after);

        var revoked = Assert.Single(await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>());
        var rejected = Assert.Single(await (await factory.CreateClientFor(other).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>());
        Assert.Equal((ReservationStatus.Revoked, "Inventário do acervo"), (revoked.Status, revoked.DecisionReason));
        Assert.Equal((ReservationStatus.Rejected, "Inventário do acervo"), (rejected.Status, rejected.DecisionReason));
    }

    [Fact]
    public async Task Bloqueio_encerrado_antes_de_comecar_nao_atinge_reservas()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);
        var block = await factory.CreateBlockAsync(BlockTargetType.Room, structure.CabinId, WeekdayRange(8, durationMinutes: 600));
        var manager = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);
        await manager.PostAsync($"/api/manager/blocks/{block.Id}/end", null);

        var affected = await (await manager.GetAsync($"/api/manager/blocks/{block.Id}/affected-reservations")).Content.ReadJsonAsync<List<ManagedReservationResponse>>();

        Assert.Empty(affected);
    }
}
