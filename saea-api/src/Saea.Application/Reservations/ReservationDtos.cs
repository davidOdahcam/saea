using Saea.Domain.Enums;

namespace Saea.Application.Reservations;

public sealed record AvailabilityRequest(DateTime Start, int DurationMinutes);

public enum UnavailableReason
{
    Reserved = 1,
    Blocked = 2
}

/// <summary><see cref="RoomId"/> é a própria sala ou a sala da mesa.</summary>
public sealed record ResourceAvailabilityResponse(
    Guid Id,
    ResourceType Type,
    string ExternalId,
    string Name,
    Guid RoomId,
    string RoomName,
    int? Capacity,
    bool Available,
    UnavailableReason? Reason = null);

public sealed record FloorAvailabilityResponse(Guid FloorId, DateTime Start, DateTime End, IReadOnlyList<ResourceAvailabilityResponse> Resources);

public sealed record CreateReservationRequest(ResourceType ResourceType, Guid ResourceId, DateTime Start, int DurationMinutes, string? Notes);

public sealed record ReservationResponse(
    Guid Id,
    ResourceType ResourceType,
    Guid ResourceId,
    string ResourceExternalId,
    string ResourceName,
    string RoomName,
    string FloorName,
    Guid BuildingId,
    string BuildingCode,
    string BuildingName,
    DateTime Start,
    DateTime End,
    ReservationStatus Status,
    string? Notes,
    string? DecisionReason,
    DateTime? DecidedAt,
    DateTime CreatedAt,
    bool CanCancel,
    DateTime? CheckedInAt,
    DateTime CheckInOpensAt,
    DateTime CheckInClosesAt);

public sealed record ManagedReservationResponse(
    Guid Id,
    ResourceType ResourceType,
    Guid ResourceId,
    string ResourceExternalId,
    string ResourceName,
    string RoomName,
    string FloorName,
    Guid BuildingId,
    string BuildingCode,
    string BuildingName,
    DateTime Start,
    DateTime End,
    ReservationStatus Status,
    string? Notes,
    string? DecisionReason,
    DateTime? DecidedAt,
    DateTime CreatedAt,
    Guid UserId,
    string UserName,
    string UserEmail,
    DateTime? CheckedInAt);

public sealed record DecisionRequest(string Reason);

public sealed record ApprovedReservationsQuery(DateTime? From, DateTime? To);

public sealed record CheckInRequest(string Code);

public sealed record AttendanceStandingResponse(int RecentNoShows, int NoShowLimit, int NoShowWindowDays, int SuspensionDays, DateTime? SuspendedUntil);
