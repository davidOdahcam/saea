using Microsoft.Extensions.Options;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications.Email;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;
using Saea.Domain.Notifications.Repositories;
using Saea.Domain.Reservations;

namespace Saea.Application.Notifications;

public interface IReservationNotifier
{
    /// <summary>
    /// Só registra o aviso: ele é gravado no mesmo SaveChanges da decisão e enviado depois. Com o envio
    /// desligado, nada é registrado.
    /// </summary>
    void NotifyDecision(ReservationDetails details);

    void NotifyReminder(ReservationDetails details);
}

public sealed class ReservationNotifier(
    INotificationRepository notifications,
    IDateTimeProvider clock,
    IOptions<EmailSettings> email,
    IOptions<ReservationPolicySettings> policy) : IReservationNotifier
{
    public void NotifyDecision(ReservationDetails details)
    {
        var reservation = details.Reservation;
        var type = reservation.Status switch
        {
            ReservationStatus.Approved => NotificationType.ReservationApproved,
            ReservationStatus.Rejected => NotificationType.ReservationRejected,
            ReservationStatus.Revoked => NotificationType.ReservationRevoked,
            _ => throw new InvalidOperationException($"A reserva {reservation.Id} não tem decisão do gestor a avisar ({reservation.Status}).")
        };

        Register(type, details, expiresAt: reservation.Period.End);
    }

    public void NotifyReminder(ReservationDetails details)
    {
        var reservation = details.Reservation;
        if (reservation.Status != ReservationStatus.Approved)
            throw new InvalidOperationException($"Só a reserva aprovada tem lembrete; a {reservation.Id} está {reservation.Status}.");

        Register(NotificationType.ReservationReminder, details, expiresAt: reservation.Period.Start);
    }

    private void Register(NotificationType type, ReservationDetails details, DateTime expiresAt)
    {
        if (!email.Value.Enabled)
            return;

        var now = clock.UtcNow;
        var context = new EmailContext(now, clock.BusinessTimeZone, email.Value.SiteUrl, policy.Value.Attendance, policy.Value.CancellationCutoff);
        var content = ReservationEmails.Compose(type, details, context);
        notifications.Add(Notification.ForReservation(type, details.Reservation.UserId, details.Reservation.Id,
            details.UserEmail, details.UserName, content.Subject, EmailTemplate.RenderText(content), EmailTemplate.RenderHtml(content), now, expiresAt));
    }
}
