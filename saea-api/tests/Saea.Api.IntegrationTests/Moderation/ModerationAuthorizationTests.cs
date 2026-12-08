using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Application.Users;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Moderation;

[Collection(nameof(ApiCollection))]
public class ModerationAuthorizationTests(SaeaApiFactory factory)
{
    public static TheoryData<string, string> Endpoints => new()
    {
        { "GET", "/api/manager/reservations/pending" },
        { "GET", "/api/manager/reservations" },
        { "POST", "/api/manager/reservations/{id}/approve" },
        { "POST", "/api/manager/reservations/{id}/reject" },
        { "POST", "/api/manager/reservations/{id}/revoke" }
    };

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string url)
        => method == "GET"
            ? client.GetAsync(url.Replace("{id}", Guid.NewGuid().ToString()))
            : client.PostAsJsonAsync(url.Replace("{id}", Guid.NewGuid().ToString()), new DecisionRequest("Motivo"), HttpContentExtensions.JsonOptions);

    private static Task<HttpResponseMessage> DecideAsync(HttpClient client, Guid id, string decision)
        => decision == "approve"
            ? client.PostAsync($"/api/manager/reservations/{id}/approve", null)
            : client.PostAsJsonAsync($"/api/manager/reservations/{id}/{decision}", new DecisionRequest("Motivo"), HttpContentExtensions.JsonOptions);

    private async Task<List<ReservationStatus>> StatusesAsync(params Guid[] ids)
    {
        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Reservations.AsNoTracking()
            .Where(r => ids.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Status);
        return ids.Select(id => saved[id]).ToList();
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Membro_nao_tem_acesso_a_moderacao(string method, string url)
    {
        var response = await SendAsync(await factory.CreateClientAsync(), method, url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Moderacao_exige_sessao(string method, string url)
    {
        var response = await SendAsync(factory.CreateClient(), method, url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Administrador_modera_qualquer_edificio()
    {
        var first = await factory.CreateStructureAsync();
        var second = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var inFirst = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, first.ReservableDeskId, WeekdayRange(10));
        var inSecond = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, second.ReservableDeskId, WeekdayRange(10));
        var client = await factory.CreateClientAsync(UserRole.Admin);

        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(client, inFirst.Id, "approve")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(client, inSecond.Id, "approve")).StatusCode);
    }

    [Fact]
    public async Task Gestor_modera_so_o_edificio_a_que_esta_vinculado()
    {
        var mine = await factory.CreateStructureAsync();
        var other = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var here = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, mine.ReservableDeskId, WeekdayRange(10));
        var pendingThere = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, other.ReservableDeskId, WeekdayRange(10));
        var approvedThere = await factory.CreateReservationAsync(member.Id, ResourceType.Room, other.CabinId, WeekdayRange(14), approved: true);
        var client = await factory.CreateClientAsync(UserRole.Manager, mine.BuildingId);

        var approvedHere = await DecideAsync(client, here.Id, "approve");
        HttpResponseMessage[] refused =
        [
            await DecideAsync(client, pendingThere.Id, "approve"),
            await DecideAsync(client, pendingThere.Id, "reject"),
            await DecideAsync(client, approvedThere.Id, "revoke")
        ];

        Assert.Equal(HttpStatusCode.OK, approvedHere.StatusCode);
        foreach (var response in refused)
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(ErrorCodes.BuildingNotManaged, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
        }
        Assert.Equal([ReservationStatus.Pending, ReservationStatus.Approved], await StatusesAsync(pendingThere.Id, approvedThere.Id));
    }

    [Fact]
    public async Task Troca_de_edificio_vale_na_operacao_seguinte_mesmo_com_o_token_antigo()
    {
        var first = await factory.CreateStructureAsync();
        var second = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var inFirst = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, first.ReservableDeskId, WeekdayRange(10));
        var inSecond = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, second.ReservableDeskId, WeekdayRange(10));
        var manager = await factory.CreateUserAsync(UserRole.Manager, buildingId: first.BuildingId);
        var client = factory.CreateClientFor(manager);

        var moved = await (await factory.CreateClientAsync(UserRole.Admin)).PutAsJsonAsync($"/api/users/{manager.Id}",
            new UpdateUserRequest(manager.FullName, UserRole.Manager, second.BuildingId), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await DecideAsync(client, inFirst.Id, "approve")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(client, inSecond.Id, "approve")).StatusCode);
    }

    [Fact]
    public async Task Gestor_rebaixado_ou_inativado_perde_a_gestao_mesmo_com_o_token_antigo()
    {
        var structure = await factory.CreateStructureAsync();
        var demoted = await factory.CreateUserAsync(UserRole.Manager, buildingId: structure.BuildingId);
        var deactivated = await factory.CreateUserAsync(UserRole.Manager, buildingId: structure.BuildingId);
        HttpClient[] oldTokens = [factory.CreateClientFor(demoted), factory.CreateClientFor(deactivated)];
        var admin = await factory.CreateClientAsync(UserRole.Admin);

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/users/{demoted.Id}",
            new UpdateUserRequest(demoted.FullName, UserRole.Member), HttpContentExtensions.JsonOptions)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsync($"/api/users/{deactivated.Id}/deactivate", null)).StatusCode);

        foreach (var client in oldTokens)
        {
            var response = await client.GetAsync("/api/manager/reservations/pending");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
        }
    }

    [Fact]
    public async Task Decisao_registra_quem_decidiu_e_quando()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var manager = await factory.CreateUserAsync(UserRole.Manager, buildingId: structure.BuildingId);
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        var before = DateTime.UtcNow;

        await factory.CreateClientFor(manager).PostAsync($"/api/manager/reservations/{pending.Id}/approve", null);

        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Reservations.AsNoTracking().SingleAsync(r => r.Id == pending.Id);
        Assert.Equal(manager.Id, saved.DecidedById);
        Assert.InRange(saved.DecidedAt!.Value, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public async Task Pedido_vencido_nao_pode_ser_rejeitado()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var expired = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, TimeRange.FromDuration(DateTime.UtcNow.AddMinutes(-10), 60));

        var response = await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).PostAsJsonAsync($"/api/manager/reservations/{expired.Id}/reject",
            new DecisionRequest("Fora do prazo"), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationExpired, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Reserva_cancelada_pelo_autor_nao_pode_ser_decidida()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        await factory.CreateClientFor(member).PostAsync($"/api/reservations/{pending.Id}/cancel", null);

        var response = await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).PostAsync($"/api/manager/reservations/{pending.Id}/approve", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }
}
