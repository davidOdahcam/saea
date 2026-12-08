using Saea.Domain.Enums;

namespace Saea.Application.Blocks;

public sealed record CreateBlockRequest(BlockTargetType TargetType, Guid TargetId, DateTime Start, DateTime End, string Reason);

/// <summary><see cref="End"/> é o fim efetivo: o previsto ou o do encerramento antecipado (<see cref="EndedAt"/>).</summary>
public sealed record BlockResponse(
    Guid Id,
    BlockTargetType TargetType,
    Guid TargetId,
    string TargetName,
    string? TargetExternalId,
    string? RoomName,
    string? FloorName,
    Guid BuildingId,
    string BuildingCode,
    string BuildingName,
    DateTime Start,
    DateTime End,
    DateTime? EndedAt,
    string Reason,
    bool Active,
    DateTime CreatedAt,
    string CreatedByName);

public sealed record BlockScopeRequest(BlockTargetType TargetType, Guid TargetId, DateTime Start, DateTime End);

public sealed record AffectedReservationsResult(int Revoked, int Rejected);
