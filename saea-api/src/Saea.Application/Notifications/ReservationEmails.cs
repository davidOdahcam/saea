using System.Globalization;
using Saea.Application.Notifications.Email;
using Saea.Domain.Buildings;
using Saea.Domain.Enums;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;

namespace Saea.Application.Notifications;

internal sealed record EmailContext(DateTime UtcNow, TimeZoneInfo TimeZone, string SiteUrl, AttendancePolicy Attendance, TimeSpan CancellationCutoff);

internal static class ReservationEmails
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static EmailContent Compose(NotificationType type, ReservationDetails details, EmailContext context)
    {
        var reservation = details.Reservation;
        var (title, tone) = type switch
        {
            NotificationType.ReservationApproved => ("Reserva aprovada", EmailTone.Success),
            NotificationType.ReservationRejected => ("Reserva rejeitada", EmailTone.Danger),
            NotificationType.ReservationRevoked => ("Reserva revogada", EmailTone.Danger),
            NotificationType.ReservationReminder => ("Lembrete de reserva", EmailTone.Info),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Aviso sem texto definido.")
        };
        var start = Local(reservation.Period.Start, context);
        var reason = string.IsNullOrWhiteSpace(reservation.DecisionReason) ? null : new EmailNotice("Motivo", reservation.DecisionReason);
        var content = new EmailContent
        {
            Subject = $"{title}: {ResourceTitle(details.Resource)} em {Day(start)} às {Time(start)}",
            Title = title,
            Preheader = Where(details, context),
            Tone = tone,
            Greeting = $"Olá, {details.UserName}.",
            Details = Summary(details, context)
        };

        return type switch
        {
            NotificationType.ReservationApproved => content with
            {
                Preheader = CheckInWindow(reservation, context),
                Intro = ["Sua reserva foi aprovada."],
                Notes = CancellationDeadline(reservation, context) is { } deadline
                    ? [CheckInRule(reservation, context), $"Se não puder comparecer, cancele a reserva em Minhas reservas até {deadline}."]
                    : [CheckInRule(reservation, context)],
                Action = MyReservations(context)
            },
            NotificationType.ReservationRejected => content with
            {
                Preheader = reason is null ? content.Preheader : $"Motivo: {reason.Text}",
                Intro = ["Seu pedido de reserva foi rejeitado."],
                Notice = reason,
                Action = new EmailAction("Escolher outro horário", Link(context, "member/reserve"), "Se precisar, escolha outro horário ou outro recurso em")
            },
            NotificationType.ReservationRevoked => content with
            {
                Preheader = reason is null ? content.Preheader : $"Motivo: {reason.Text}",
                Intro = ["Sua reserva foi revogada, e o horário não está mais reservado para você."],
                Notice = reason,
                Action = new EmailAction("Fazer nova reserva", Link(context, "member/reserve"), "Se precisar, faça uma nova reserva em")
            },
            _ => content with
            {
                Preheader = CheckInWindow(reservation, context),
                Intro = [$"Sua reserva começa às {Time(start)}."],
                Notes = [CheckInRule(reservation, context)],
                Action = MyReservations(context)
            }
        };
    }

    private static EmailAction MyReservations(EmailContext context)
        => new("Ver minhas reservas", Link(context, "member/reservations"), "Acompanhe suas reservas em");

    private static List<EmailDetail> Summary(ReservationDetails details, EmailContext context)
    {
        var start = Local(details.Reservation.Period.Start, context);
        var end = Local(details.Reservation.Period.End, context);
        return
        [
            new("Recurso", ResourceLabel(details.Resource)),
            new("Local", Place(details.Resource)),
            new("Data", start.ToString("dddd, dd/MM/yyyy", PtBr)),
            new("Horário", $"{Time(start)} às {Time(end)}")
        ];
    }

    private static string Where(ReservationDetails details, EmailContext context)
        => $"{Place(details.Resource)}, das {Time(Local(details.Reservation.Period.Start, context))} às {Time(Local(details.Reservation.Period.End, context))}";

    private static string CheckInWindow(Reservation reservation, EmailContext context)
    {
        var window = context.Attendance.CheckInWindow(reservation.Period);
        return $"Faça o check-in das {Time(Local(window.Start, context))} às {Time(Local(window.End, context))}.";
    }

    private static string CheckInRule(Reservation reservation, EmailContext context)
    {
        var window = context.Attendance.CheckInWindow(reservation.Period);
        return $"Ao chegar, faça o check-in pelo QR Code do espaço, das {Time(Local(window.Start, context))} às {Time(Local(window.End, context))}. " +
               "Sem check-in, o horário é liberado para outras pessoas e a reserva conta como não comparecimento.";
    }

    private static string? CancellationDeadline(Reservation reservation, EmailContext context)
    {
        var deadline = reservation.Period.Start - context.CancellationCutoff;
        if (deadline <= context.UtcNow)
            return null;
        var local = Local(deadline, context);
        return $"{Day(local)} às {Time(local)}";
    }

    /// <summary>Recursos sem nome próprio (o nome é o próprio ExternalId) aparecem como "Mesa RDAF-00005".</summary>
    private static string ResourceTitle(ResourceLocation resource)
        => string.Equals(resource.Name, resource.ExternalId, StringComparison.OrdinalIgnoreCase)
            ? $"{(resource.Type == ResourceType.Room ? "Sala" : "Mesa")} {Code(resource)}"
            : resource.Name;

    private static string ResourceLabel(ResourceLocation resource)
    {
        var title = ResourceTitle(resource);
        var code = Code(resource);
        return title.Contains(code, StringComparison.OrdinalIgnoreCase) ? title : $"{title} ({code})";
    }

    private static string Code(ResourceLocation resource)
    {
        var prefix = resource.Type == ResourceType.Room ? ExternalIds.RoomPrefix : ExternalIds.DeskPrefix;
        return resource.ExternalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? resource.ExternalId[prefix.Length..] : resource.ExternalId;
    }

    private static string Place(ResourceLocation resource)
        => resource.Type == ResourceType.Desk
            ? $"{resource.RoomName} · {resource.FloorName} · {resource.BuildingName}"
            : $"{resource.FloorName} · {resource.BuildingName}";

    private static string Link(EmailContext context, string path) => $"{context.SiteUrl.TrimEnd('/')}/{path}";

    private static DateTime Local(DateTime utc, EmailContext context)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), context.TimeZone);

    private static string Day(DateTime local) => local.ToString("dd/MM", PtBr);

    private static string Time(DateTime local) => local.ToString("HH:mm", PtBr);
}
