using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;
using Saea.Infra.Persistence;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Notifications;

[Collection(nameof(ApiCollection))]
public class NotificationDeliveryTests(SaeaApiFactory factory)
{
    /// <summary>Nos testes, a rotina de envio roda a cada segundo.</summary>
    private async Task<Notification> WaitForNotificationAsync(Guid reservationId, Func<Notification, bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            using (var scope = factory.Services.CreateScope())
            {
                var notification = await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Notifications
                    .AsNoTracking()
                    .SingleOrDefaultAsync(n => n.ReservationId == reservationId);
                if (notification is not null && condition(notification))
                    return notification;
            }

            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"O aviso da reserva {reservationId} não chegou à situação esperada.");
            await Task.Delay(200);
        }
    }

    private async Task<Guid> ApproveNewReservationAsync(Guid memberId)
    {
        var structure = await factory.CreateStructureAsync();
        var pending = await factory.CreateReservationAsync(memberId, ResourceType.Desk, structure.ReservableDeskId, WeekdayRange(10));
        var response = await (await factory.CreateClientAsync(UserRole.Manager, structure.BuildingId)).PostAsync($"/api/manager/reservations/{pending.Id}/approve", null);
        response.EnsureSuccessStatusCode();
        return pending.Id;
    }

    [Fact]
    public async Task Aviso_da_aprovacao_chega_ao_autor_pela_rotina_de_envio()
    {
        var member = await factory.CreateUserAsync();

        var reservationId = await ApproveNewReservationAsync(member.Id);

        var notification = await WaitForNotificationAsync(reservationId, n => n.SentAt is not null);
        Assert.Equal((1, (string?)null), (notification.Attempts, notification.LastError));
        var email = Assert.Single(factory.Emails.Sent, m => m.ToAddress == member.Email);
        Assert.Equal((member.FullName, notification.Subject, notification.Body, notification.HtmlBody), (email.ToName, email.Subject, email.Body, email.HtmlBody));
        Assert.StartsWith("<!DOCTYPE html>", email.HtmlBody);
        Assert.StartsWith("Reserva aprovada: ", email.Subject);
        Assert.Contains(factory.Logs.Entries, e => e.EventId.Name == "NotificationSent" && Equals(e.Properties["NotificationId"], notification.Id));
    }

    [Fact]
    public async Task Falha_no_envio_fica_registrada_e_o_aviso_espera_a_proxima_tentativa()
    {
        var member = await factory.CreateUserAsync();
        factory.Emails.FailFor(member.Email);

        var reservationId = await ApproveNewReservationAsync(member.Id);

        var notification = await WaitForNotificationAsync(reservationId, n => n.Attempts > 0);
        Assert.Equal((1, (DateTime?)null, "Conexão recusada pelo servidor SMTP."), (notification.Attempts, notification.SentAt, notification.LastError));
        Assert.InRange(notification.NextAttemptAt, DateTime.UtcNow.AddSeconds(30), DateTime.UtcNow.AddMinutes(1).AddSeconds(1));
        Assert.DoesNotContain(factory.Emails.Sent, m => m.ToAddress == member.Email);
        Assert.Contains(factory.Logs.Entries, e => e.EventId.Name == "NotificationFailed" && Equals(e.Properties["NotificationId"], notification.Id));
    }

    [Fact]
    public async Task Lembrete_sai_uma_vez_antes_do_inicio_da_reserva_aprovada()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var reservation = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId,
            TimeRange.FromDuration(DateTime.UtcNow.AddMinutes(30), 60), approved: true, decidedAt: DateTime.UtcNow.AddHours(-2));
        var lateMember = await factory.CreateUserAsync();
        var lateApproval = await factory.CreateReservationAsync(lateMember.Id, ResourceType.Desk, structure.OtherReservableDeskId,
            TimeRange.FromDuration(DateTime.UtcNow.AddMinutes(30), 60), approved: true);

        var reminder = await WaitForNotificationAsync(reservation.Id, n => n.SentAt is not null);

        Assert.Equal((NotificationType.ReservationReminder, reservation.Period.Start), (reminder.Type, reminder.ExpiresAt));
        var email = Assert.Single(factory.Emails.Sent, m => m.ToAddress == member.Email);
        Assert.StartsWith("Lembrete de reserva: ", email.Subject);

        await Task.Delay(TimeSpan.FromSeconds(2.5));
        await WaitForNotificationAsync(reservation.Id, n => n.Id == reminder.Id);
        Assert.Single(factory.Emails.Sent, m => m.ToAddress == member.Email);
        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Notifications.AnyAsync(n => n.ReservationId == lateApproval.Id));
    }
}
