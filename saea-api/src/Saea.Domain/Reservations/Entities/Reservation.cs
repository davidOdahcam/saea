using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Domain.Reservations.Entities;

public class Reservation : Entity
{
    public const int MaxNotesLength = 1000;
    public const int MaxReasonLength = 500;

    public Guid UserId { get; private set; }
    public ResourceType ResourceType { get; private set; }
    public Guid? RoomId { get; private set; }
    public Guid? DeskId { get; private set; }
    public TimeRange Period { get; private set; } = default!;
    public string? Notes { get; private set; }

    /// <summary>Situação gravada; para a exibida, que considera o tempo e o check-in, use <see cref="StatusAt"/>.</summary>
    public ReservationStatus Status { get; private set; }

    public Guid? DecidedById { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? DecisionReason { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public DateTime? CheckedInAt { get; private set; }

    private Reservation() { }

    private Reservation(Guid userId, ResourceType resourceType, Guid resourceId, TimeRange period, string? notes)
    {
        if (userId == Guid.Empty)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidData, "O autor da reserva é obrigatório.");
        if (resourceId == Guid.Empty)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidData, "O recurso da reserva é obrigatório.");

        UserId = userId;
        ResourceType = resourceType;
        RoomId = resourceType == ResourceType.Room ? resourceId : null;
        DeskId = resourceType == ResourceType.Desk ? resourceId : null;
        Period = period ?? throw new ArgumentNullException(nameof(period));
        Notes = NormalizeNotes(notes);
        Status = ReservationStatus.Pending;
    }

    public static Reservation ForRoom(Guid userId, Guid roomId, TimeRange period, string? notes = null)
        => new(userId, ResourceType.Room, roomId, period, notes);

    public static Reservation ForDesk(Guid userId, Guid deskId, TimeRange period, string? notes = null)
        => new(userId, ResourceType.Desk, deskId, period, notes);

    public Guid ResourceId => RoomId ?? DeskId!.Value;

    public ReservationStatus StatusAt(DateTime utcNow, AttendancePolicy attendance)
    {
        var status = DecisionStatusAt(utcNow);
        if (status != ReservationStatus.Approved)
            return status;
        if (CheckedInAt is not null)
            return utcNow < Period.End ? ReservationStatus.InProgress : ReservationStatus.Completed;
        return utcNow >= attendance.CheckInWindow(Period).End ? ReservationStatus.NoShow : ReservationStatus.Approved;
    }

    /// <summary>Pode estar no futuro, se a janela de check-in ainda não fechou.</summary>
    public DateTime? NoShowAt(AttendancePolicy attendance)
        => Status == ReservationStatus.Approved && CheckedInAt is null ? attendance.CheckInWindow(Period).End : null;

    /// <summary>Se ocupa o recurso e conta no limite do usuário. O não comparecimento libera o horário.</summary>
    public bool IsActiveAt(DateTime utcNow, AttendancePolicy attendance)
        => StatusAt(utcNow, attendance) is ReservationStatus.Pending or ReservationStatus.Approved or ReservationStatus.InProgress;

    public bool CanBeCancelledAt(DateTime utcNow, TimeSpan approvedCutoff) => DecisionStatusAt(utcNow) switch
    {
        ReservationStatus.Pending => true,
        ReservationStatus.Approved => Period.Start - utcNow >= approvedCutoff,
        _ => false
    };

    public void Approve(Guid managerId, DateTime utcNow)
    {
        EnsurePendingAt(utcNow, "aprovada");
        Decide(ReservationStatus.Approved, managerId, utcNow, reason: null);
    }

    public void Reject(Guid managerId, string? reason, DateTime utcNow)
    {
        EnsurePendingAt(utcNow, "rejeitada");
        Decide(ReservationStatus.Rejected, managerId, utcNow, RequireReason(reason));
    }

    public void Revoke(Guid managerId, string? reason, DateTime utcNow)
    {
        if (Status != ReservationStatus.Approved)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidStatus, "Só uma reserva aprovada pode ser revogada.");
        if (Period.End <= utcNow)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidStatus, "A reserva já terminou e não pode mais ser revogada.");

        Decide(ReservationStatus.Revoked, managerId, utcNow, RequireReason(reason));
    }

    public void Cancel(Guid userId, DateTime utcNow, TimeSpan approvedCutoff)
    {
        if (userId != UserId)
            throw new ForbiddenException(ErrorCodes.ReservationNotOwner, "Só o autor da reserva pode cancelá-la.");

        switch (DecisionStatusAt(utcNow))
        {
            case ReservationStatus.Pending:
                break;
            case ReservationStatus.Approved when Period.Start - utcNow >= approvedCutoff:
                break;
            case ReservationStatus.Approved:
                throw new BusinessRuleException(ErrorCodes.ReservationCancelDeadline,
                    $"Reservas aprovadas só podem ser canceladas até {DescribeDuration(approvedCutoff)} antes do início.",
                    (int)approvedCutoff.TotalMinutes);
            case ReservationStatus.Expired:
                throw new BusinessRuleException(ErrorCodes.ReservationExpired, "A reserva expirou: o horário de início passou sem aprovação.");
            default:
                throw new BusinessRuleException(ErrorCodes.ReservationInvalidStatus, "Esta reserva não pode mais ser cancelada.");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAt = utcNow;
        Touch();
    }

    public void CheckIn(Guid userId, DateTime utcNow, AttendancePolicy attendance, TimeZoneInfo businessTimeZone)
    {
        if (userId != UserId)
            throw new ForbiddenException(ErrorCodes.ReservationNotOwner, "Só o autor da reserva pode fazer o check-in.");

        switch (DecisionStatusAt(utcNow))
        {
            case ReservationStatus.Approved:
                break;
            case ReservationStatus.Pending:
                throw new BusinessRuleException(ErrorCodes.CheckInNotApproved,
                    "A reserva ainda não foi aprovada pelo gestor; o check-in vale só para reservas aprovadas.");
            case ReservationStatus.Expired:
                throw new BusinessRuleException(ErrorCodes.ReservationExpired, "A reserva expirou: o horário de início passou sem aprovação.");
            default:
                throw new BusinessRuleException(ErrorCodes.ReservationInvalidStatus, "Esta reserva não está mais valendo.");
        }

        if (CheckedInAt is { } checkedIn)
            throw new BusinessRuleException(ErrorCodes.ReservationAlreadyCheckedIn,
                $"O check-in desta reserva já foi feito às {LocalTime(checkedIn, businessTimeZone)}.", LocalTime(checkedIn, businessTimeZone));

        var window = attendance.CheckInWindow(Period);
        if (utcNow < window.Start)
            throw new BusinessRuleException(ErrorCodes.CheckInNotOpen,
                $"O check-in desta reserva abre às {LocalTime(window.Start, businessTimeZone)}, {DescribeDuration(attendance.CheckInOpensBefore)} antes do início.",
                LocalTime(window.Start, businessTimeZone));
        if (utcNow >= window.End)
            throw new BusinessRuleException(ErrorCodes.CheckInClosed,
                $"O prazo para o check-in terminou às {LocalTime(window.End, businessTimeZone)}; a reserva conta como não comparecimento, e o horário foi liberado para outras reservas.",
                LocalTime(window.End, businessTimeZone));

        CheckedInAt = utcNow;
        Touch();
    }

    private ReservationStatus DecisionStatusAt(DateTime utcNow)
        => Status == ReservationStatus.Pending && Period.Start <= utcNow ? ReservationStatus.Expired : Status;

    private static string LocalTime(DateTime utc, TimeZoneInfo zone) => TimeZoneInfo.ConvertTimeFromUtc(utc, zone).ToString("HH:mm");

    private void EnsurePendingAt(DateTime utcNow, string action)
    {
        var status = DecisionStatusAt(utcNow);
        if (status == ReservationStatus.Expired)
            throw new BusinessRuleException(ErrorCodes.ReservationExpired, $"A reserva expirou: o horário de início passou e ela não pode mais ser {action}.");
        if (status != ReservationStatus.Pending)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidStatus, $"Só uma reserva pendente pode ser {action}.");
    }

    private void Decide(ReservationStatus status, Guid managerId, DateTime utcNow, string? reason)
    {
        if (managerId == Guid.Empty)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidData, "O responsável pela decisão é obrigatório.");

        Status = status;
        DecidedById = managerId;
        DecidedAt = utcNow;
        DecisionReason = reason;
        Touch();
    }

    private static string? NormalizeNotes(string? notes)
    {
        var trimmed = notes?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        if (trimmed.Length > MaxNotesLength)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidData, $"As observações devem ter no máximo {MaxNotesLength} caracteres.", MaxNotesLength);
        return trimmed;
    }

    private static string RequireReason(string? reason)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidData, "Informe o motivo.");
        if (trimmed.Length > MaxReasonLength)
            throw new BusinessRuleException(ErrorCodes.ReservationInvalidData, $"O motivo deve ter no máximo {MaxReasonLength} caracteres.", MaxReasonLength);
        return trimmed;
    }

    private static string DescribeDuration(TimeSpan duration)
    {
        var minutes = (int)duration.TotalMinutes;
        if (minutes % 60 != 0)
            return $"{minutes} minutos";
        var hours = minutes / 60;
        return hours == 1 ? "1 hora" : $"{hours} horas";
    }
}
