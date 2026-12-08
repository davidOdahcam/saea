using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Reservations;

[Collection(nameof(ApiCollection))]
public class AttendanceTests(SaeaApiFactory factory)
{
    private async Task AddNoShowsAsync(Guid userId, Guid deskId, params int[] daysAgo)
    {
        foreach (var days in daysAgo)
            await factory.CreateReservationAsync(userId, ResourceType.Desk, deskId,
                TimeRange.FromDuration(DateTime.UtcNow.AddDays(-days), 60), approved: true);
    }

    [Fact]
    public async Task Minhas_reservas_mostram_nao_comparecimento_e_reserva_concluida()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var start = DateTime.UtcNow.AddDays(-1);
        var absent = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId,
            TimeRange.FromDuration(start, 60), approved: true);
        var attended = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId,
            TimeRange.FromDuration(start, 60), approved: true, checkedInAt: start.AddMinutes(-5));

        var mine = await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine")).Content.ReadJsonAsync<List<ReservationResponse>>();

        Assert.Equal(ReservationStatus.NoShow, mine.Single(r => r.Id == absent.Id).Status);
        Assert.Equal(ReservationStatus.Completed, mine.Single(r => r.Id == attended.Id).Status);
    }

    [Fact]
    public async Task Tres_nao_comparecimentos_suspendem_as_novas_reservas()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var client = factory.CreateClientFor(member);
        await AddNoShowsAsync(member.Id, structure.OtherReservableDeskId, 5, 3);

        var warned = await (await client.GetAsync("/api/reservations/mine/standing")).Content.ReadJsonAsync<AttendanceStandingResponse>();
        Assert.Equal(new AttendanceStandingResponse(2, 3, 30, 7, null), warned);

        await AddNoShowsAsync(member.Id, structure.OtherReservableDeskId, 1);
        var suspended = await (await client.GetAsync("/api/reservations/mine/standing")).Content.ReadJsonAsync<AttendanceStandingResponse>();
        Assert.Equal(3, suspended.RecentNoShows);
        Assert.NotNull(suspended.SuspendedUntil);
        Assert.InRange(suspended.SuspendedUntil.Value, DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(7));

        var refused = await client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(ResourceType.Desk, structure.ReservableDeskId, Weekday(10), 60, null), HttpContentExtensions.JsonOptions);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        var error = await refused.Content.ReadJsonAsync<ErrorResponse>();
        Assert.Equal(ErrorCodes.UserSuspended, error.Code);
        Assert.StartsWith("Suas novas reservas estão suspensas até ", error.Detail);
    }

    [Fact]
    public async Task Check_in_feito_nao_conta_como_falta()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        foreach (var days in new[] { 3, 2, 1 })
        {
            var start = DateTime.UtcNow.AddDays(-days);
            await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId,
                TimeRange.FromDuration(start, 60), approved: true, checkedInAt: start);
        }

        var standing = await (await factory.CreateClientFor(member).GetAsync("/api/reservations/mine/standing")).Content.ReadJsonAsync<AttendanceStandingResponse>();

        Assert.Equal(0, standing.RecentNoShows);
        Assert.Null(standing.SuspendedUntil);
    }
}
