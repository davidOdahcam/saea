namespace Saea.Domain.Common.Exceptions;

/// <summary>Códigos estáveis: o site e os testes dependem deles. O texto exibido vem da mensagem da exceção.</summary>
public static class ErrorCodes
{
    public const string Unknown = "unknown";
    public const string ValidationError = "validation.error";
    public const string DuplicateRecord = "conflict.duplicate";
    public const string Busy = "conflict.busy";
    public const string ConcurrentChange = "conflict.concurrent_change";
    public const string Unauthenticated = "auth.unauthenticated";
    public const string Forbidden = "auth.forbidden";
    public const string InvalidCredentials = "auth.invalid_credentials";
    public const string InactiveAccount = "auth.inactive_account";
    public const string PasswordResetUnavailable = "auth.password_reset_unavailable";
    public const string PasswordResetInvalidLink = "auth.password_reset_invalid_link";
    public const string InvalidPeriod = "period.invalid";

    public const string UserInvalidData = "user.invalid_data";
    public const string EmailInUse = "user.email_in_use";
    public const string UserNotFound = "user.not_found";
    public const string UserSelfProtection = "user.self_protection";

    public const string BuildingNotFound = "building.not_found";
    public const string BuildingNotManaged = "building.not_managed";
    public const string FloorNotFound = "floor.not_found";
    public const string StructureInvalidData = "structure.invalid_data";
    public const string ReservableDeskInReservableRoom = "structure.reservable_desk_in_reservable_room";
    public const string ResourceNotFound = "resource.not_found";
    public const string ResourceNotReservable = "resource.not_reservable";

    public const string ReservationNotFound = "reservation.not_found";
    public const string ReservationInvalidData = "reservation.invalid_data";
    public const string ReservationInvalidStatus = "reservation.invalid_status";
    public const string ReservationExpired = "reservation.expired";
    public const string ReservationCancelDeadline = "reservation.cancel_deadline";
    public const string ReservationNotOwner = "reservation.not_owner";
    public const string ReservationInvalidDuration = "reservation.invalid_duration";
    public const string ReservationSlot = "reservation.slot";
    public const string ReservationAdvance = "reservation.advance";
    public const string ReservationOutsideHours = "reservation.outside_hours";
    public const string ReservationLimitReached = "reservation.limit_reached";
    public const string ReservationConflict = "reservation.conflict";
    public const string ReservationBlocked = "reservation.blocked";
    public const string ReservationAlreadyCheckedIn = "reservation.already_checked_in";
    public const string UserSuspended = "user.suspended";

    public const string CheckInCodeNotFound = "checkin.code_not_found";
    public const string CheckInNoReservation = "checkin.no_reservation";
    public const string CheckInNotApproved = "checkin.not_approved";
    public const string CheckInNotOpen = "checkin.not_open";
    public const string CheckInClosed = "checkin.closed";

    public const string BlockNotFound = "block.not_found";
    public const string BlockInvalidData = "block.invalid_data";
    public const string BlockAlreadyEnded = "block.already_ended";
    public const string BlockTargetNotFound = "block.target_not_found";
}
