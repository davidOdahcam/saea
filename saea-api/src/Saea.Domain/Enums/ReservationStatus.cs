namespace Saea.Domain.Enums;

public enum ReservationStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4,
    Revoked = 5,

    // Nunca gravadas: Reservation.StatusAt as calcula na consulta, a partir do tempo e do check-in.
    Expired = 6,
    InProgress = 7,
    Completed = 8,
    NoShow = 9
}
