using Saea.Domain.Blocks.Entities;

namespace Saea.Domain.Blocks;

public sealed record BlockDetails(
    Block Block,
    string TargetName,
    string? TargetExternalId,
    string? RoomName,
    string? FloorName,
    Guid BuildingId,
    string BuildingCode,
    string BuildingName,
    string CreatedByName);
