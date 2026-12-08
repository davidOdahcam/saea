using Saea.Domain.Enums;

namespace Saea.Domain.Buildings;

public sealed record ResourceLocation(
    Guid Id,
    ResourceType Type,
    string ExternalId,
    string Name,
    bool IsReservableUnit,
    Guid RoomId,
    string RoomName,
    Guid FloorId,
    string FloorName,
    Guid BuildingId,
    string BuildingCode,
    string BuildingName);
