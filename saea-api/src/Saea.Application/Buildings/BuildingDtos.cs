using Saea.Domain.Enums;

namespace Saea.Application.Buildings;

public sealed record OperatingHoursResponse(int DayOfWeek, string OpensAt, string ClosesAt);

/// <summary>
/// Slot e antecedência vêm do edifício; o restante é comum a todos. O site usa estes valores em vez
/// de repetir as regras.
/// </summary>
public sealed record ReservationPolicyResponse(
    int SlotMinutes,
    int MinAdvanceMinutes,
    int MaxAdvanceDays,
    int MinDurationMinutes,
    int MaxDurationMinutes,
    int MaxActivePerUser,
    int CancellationCutoffMinutes,
    int CheckInOpensBeforeMinutes,
    int CheckInClosesAfterMinutes,
    int NoShowLimit,
    int NoShowWindowDays,
    int SuspensionDays);

public sealed record FloorResponse(Guid Id, string Code, string Name, int Level, string? SvgKey);

public sealed record DeskResourceResponse(Guid Id, string ExternalId, string Name, bool IsReservable);

public sealed record RoomResourceResponse(
    Guid Id,
    string ExternalId,
    string Name,
    bool IsReservable,
    int? Capacity,
    IReadOnlyList<DeskResourceResponse> Desks);

public sealed record FloorResourcesResponse(Guid FloorId, IReadOnlyList<RoomResourceResponse> Rooms);

public sealed record BuildingResponse(
    Guid Id,
    string Code,
    string Name,
    ReservationPolicyResponse Policy,
    IReadOnlyList<OperatingHoursResponse> OperatingHours);

/// <summary><see cref="RoomName"/> é a própria sala ou a sala da mesa.</summary>
public sealed record CheckInCodeResponse(Guid Id, ResourceType Type, string ExternalId, string Name, string RoomName, string Code);
