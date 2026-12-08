using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;
using Saea.Infra.Persistence;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Notifications;

[Collection(nameof(ApiCollection))]
public class DecisionNotificationTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> ApproveAsync(HttpClient client, Guid id)
        => client.PostAsync($"/api/manager/reservations/{id}/approve", content: null);

    private static Task<HttpResponseMessage> DecideWithReasonAsync(HttpClient client, Guid id, string decision, string reason)
        => client.PostAsJsonAsync($"/api/manager/reservations/{id}/{decision}", new DecisionRequest(reason), HttpContentExtensions.JsonOptions);

    private async Task<List<Notification>> NotificationsOfAsync(params Guid[] reservationIds)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        return await db.Notifications.AsNoTracking().Where(n => n.ReservationId != null && reservationIds.Contains(n.ReservationId.Value)).OrderBy(n => n.Type).ToListAsync();
    }

    [Fact]
    public async Task Aprovar_grava_o_aviso_ao_autor_com_o_recurso_e_o_local()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));

        var response = await ApproveAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), pending.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var notification = Assert.Single(await NotificationsOfAsync(pending.Id));
        Assert.Equal(NotificationType.ReservationApproved, notification.Type);
        Assert.Equal((member.Id, member.Email, member.FullName), (notification.UserId, notification.RecipientEmail, notification.RecipientName));
        Assert.StartsWith($"Reserva aprovada: Mesa {structure.BuildingCode}-00001 em ", notification.Subject);
        Assert.Contains($"Local: Sala de leitura · Andar de teste · Edifício {structure.BuildingCode}\n", notification.Body);
        Assert.Equal((pending.Period.End, (DateTime?)null), (notification.ExpiresAt, notification.SentAt));
    }

    [Fact]
    public async Task Rejeitar_e_revogar_gravam_o_aviso_com_o_motivo()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(14), approved: true);
        var manager = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        await DecideWithReasonAsync(manager, pending.Id, "reject", "Mesa em manutenção");
        await DecideWithReasonAsync(manager, approved.Id, "revoke", "Sala reservada para a banca");

        var notifications = await NotificationsOfAsync(pending.Id, approved.Id);
        Assert.Equal([(pending.Id, NotificationType.ReservationRejected), (approved.Id, NotificationType.ReservationRevoked)], notifications.Select(n => (n.ReservationId, n.Type)));
        Assert.Contains("Motivo: Mesa em manutenção", notifications[0].Body);
        Assert.Contains("Motivo: Sala reservada para a banca", notifications[1].Body);
    }

    [Fact]
    public async Task Decisao_recusada_nao_grava_aviso()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, WeekdayRange(8, durationMinutes: 720));

        var response = await ApproveAsync(await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId), pending.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Empty(await NotificationsOfAsync(pending.Id));
    }

    [Fact]
    public async Task Decisoes_simultaneas_deixam_so_o_aviso_da_que_valeu()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var pending = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        var first = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);
        var second = await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId);

        var responses = await Task.WhenAll(
            ApproveAsync(first, pending.Id),
            DecideWithReasonAsync(second, pending.Id, "reject", "Mesa em manutenção"));

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        var status = (await winner.Content.ReadJsonAsync<ManagedReservationResponse>()).Status;
        var notification = Assert.Single(await NotificationsOfAsync(pending.Id));
        Assert.Equal(status == ReservationStatus.Approved ? NotificationType.ReservationApproved : NotificationType.ReservationRejected, notification.Type);
    }

    [Fact]
    public async Task Resolver_as_reservas_afetadas_por_bloqueio_avisa_cada_autor_com_o_motivo()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var other = await factory.CreateUserAsync();
        var approved = await factory.CreateReservationAsync(member.Id, ResourceType.Room, structure.CabinId, WeekdayRange(10), approved: true);
        var pending = await factory.CreateReservationAsync(other.Id, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(11));
        var block = await factory.CreateBlockAsync(BlockTargetType.Building, structure.BuildingId, WeekdayRange(8, durationMinutes: 600), "Inventário do acervo");

        var response = await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).PostAsync($"/api/manager/blocks/{block.Id}/affected-reservations/resolve", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var notifications = await NotificationsOfAsync(approved.Id, pending.Id);
        Assert.Equal(
            [(approved.Id, member.Id, NotificationType.ReservationRevoked), (pending.Id, other.Id, NotificationType.ReservationRejected)],
            notifications.OrderByDescending(n => n.Type).Select(n => (n.ReservationId, n.UserId, n.Type)));
        Assert.All(notifications, n => Assert.Contains("Motivo: Inventário do acervo", n.Body));
    }
}
