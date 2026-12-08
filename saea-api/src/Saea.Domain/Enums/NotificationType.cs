namespace Saea.Domain.Enums;

public enum NotificationType
{
    ReservationApproved = 1,
    ReservationRejected = 2,

    /// <summary>Também quando um bloqueio atinge a reserva.</summary>
    ReservationRevoked = 3,

    ReservationReminder = 4,
    PasswordReset = 5
}
