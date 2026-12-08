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
public class CreateReservationTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, ResourceType type, Guid resourceId, DateTime start, int duration = 60, string? notes = null)
        => client.PostAsJsonAsync("/api/reservations", new CreateReservationRequest(type, resourceId, start, duration, notes), HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Membro_solicita_reserva_que_nasce_pendente()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();

        var response = await CreateAsync(factory.CreateClientFor(user), ResourceType.Desk, structure.ReservableDeskId, Weekday(10), 90, "Estudo em grupo");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var reservation = await response.Content.ReadJsonAsync<ReservationResponse>();
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal((Weekday(10), Weekday(11, 30)), (reservation.Start, reservation.End));
        Assert.Equal(($"DESK-{structure.BuildingCode}-00001", "Sala de leitura", "Andar de teste"), (reservation.ResourceExternalId, reservation.RoomName, reservation.FloorName));
        Assert.Equal(structure.BuildingCode, reservation.BuildingCode);
        Assert.True(reservation.CanCancel);

        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Reservations.SingleAsync(r => r.Id == reservation.Id);
        Assert.Equal(user.Id, saved.UserId);
        Assert.Equal("Estudo em grupo", saved.Notes);
    }

    [Fact]
    public async Task Horario_ja_reservado_resulta_em_conflito()
    {
        var structure = await factory.CreateStructureAsync();
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(await factory.CreateClientAsync(), ResourceType.Room, structure.CabinId, Weekday(10))).StatusCode);

        var response = await CreateAsync(await factory.CreateClientAsync(), ResourceType.Room, structure.CabinId, Weekday(10, 30));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationConflict, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Terceira_reserva_ativa_ultrapassa_o_limite()
    {
        var structure = await factory.CreateStructureAsync();
        var client = await factory.CreateClientAsync();
        await CreateAsync(client, ResourceType.Desk, structure.ReservableDeskId, Weekday(10));
        await CreateAsync(client, ResourceType.Desk, structure.OtherReservableDeskId, Weekday(10));

        var response = await CreateAsync(client, ResourceType.Room, structure.CabinId, Weekday(14));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.Equal(ErrorCodes.ReservationLimitReached, error.Code);
        Assert.Equal("2", Assert.Single(error.Args).ToString());
    }

    [Fact]
    public async Task Mesa_que_nao_aceita_reserva_e_recusada()
    {
        var structure = await factory.CreateStructureAsync();

        var response = await CreateAsync(await factory.CreateClientAsync(), ResourceType.Desk, structure.StaffDeskId, Weekday(10));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ResourceNotReservable, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Theory]
    [InlineData(UserRole.Manager)]
    [InlineData(UserRole.Admin)]
    public async Task Apenas_membros_solicitam_reservas(UserRole role)
    {
        var structure = await factory.CreateStructureAsync();

        var response = await CreateAsync(await factory.CreateClientAsync(role), ResourceType.Desk, structure.ReservableDeskId, Weekday(10));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Solicitacao_exige_autenticacao()
    {
        var structure = await factory.CreateStructureAsync();

        var response = await CreateAsync(factory.CreateClient(), ResourceType.Desk, structure.ReservableDeskId, Weekday(10));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
