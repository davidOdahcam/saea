using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Reservations;

[Collection(nameof(ApiCollection))]
public class ConcurrencyTests(SaeaApiFactory factory)
{
    private const int Requests = 10;

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, ResourceType type, Guid resourceId, DateTime start)
        => client.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(type, resourceId, start, 60, null), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Pedidos_simultaneos_para_o_mesmo_horario_resultam_em_uma_unica_reserva()
    {
        var structure = await factory.CreateStructureAsync();
        var clients = new List<HttpClient>();
        for (var i = 0; i < Requests; i++)
            clients.Add(await factory.CreateClientAsync());

        var responses = await Task.WhenAll(clients.Select(client => CreateAsync(client, ResourceType.Room, structure.CabinId, Weekday(10))));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        var rejected = responses.Where(r => r.StatusCode != HttpStatusCode.Created).ToList();
        Assert.Equal(Requests - 1, rejected.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        foreach (var response in rejected)
            Assert.Equal(ErrorCodes.ReservationConflict, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);

        using var scope = factory.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Reservations.CountAsync(r => r.RoomId == structure.CabinId));
    }

    [Fact]
    public async Task Pedidos_simultaneos_do_mesmo_usuario_respeitam_o_limite()
    {
        var structure = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var client = factory.CreateClientFor(user);
        await factory.CreateReservationAsync(user.Id, ResourceType.Desk, other.ReservableDeskId, WeekdayRange(8));

        var responses = await Task.WhenAll(
            CreateAsync(client, ResourceType.Room, structure.CabinId, Weekday(10)),
            CreateAsync(client, ResourceType.Desk, structure.ReservableDeskId, Weekday(10)),
            CreateAsync(client, ResourceType.Desk, structure.OtherReservableDeskId, Weekday(10)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
    }
}
