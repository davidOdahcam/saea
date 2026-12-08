using Saea.Domain.Reservations;

namespace Saea.Application.Reservations;

internal static class ManagedReservationMapping
{
    public static ManagedReservationResponse ToManagedResponse(this ReservationDetails details, DateTime now, AttendancePolicy attendance)
    {
        var (reservation, resource, userName, userEmail) = details;
        return new ManagedReservationResponse(
            reservation.Id,
            reservation.ResourceType,
            reservation.ResourceId,
            resource.ExternalId,
            resource.Name,
            resource.RoomName,
            resource.FloorName,
            resource.BuildingId,
            resource.BuildingCode,
            resource.BuildingName,
            reservation.Period.Start,
            reservation.Period.End,
            reservation.StatusAt(now, attendance),
            reservation.Notes,
            reservation.DecisionReason,
            reservation.DecidedAt,
            reservation.CreatedAt,
            reservation.UserId,
            userName,
            userEmail,
            reservation.CheckedInAt);
    }
}
