using Saea.Domain.Buildings;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Domain.Blocks.Entities;

public class Block : Entity
{
    public const int MaxReasonLength = 500;

    public BlockTargetType TargetType { get; private set; }
    public Guid? BuildingId { get; private set; }
    public Guid? RoomId { get; private set; }
    public Guid? DeskId { get; private set; }
    public TimeRange Period { get; private set; } = default!;
    public string Reason { get; private set; } = default!;
    public Guid CreatedById { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public Guid? EndedById { get; private set; }

    private Block() { }

    private Block(BlockTargetType targetType, Guid targetId, TimeRange period, string? reason, Guid createdById)
    {
        if (targetId == Guid.Empty)
            throw new BusinessRuleException(ErrorCodes.BlockInvalidData, "Escolha o que será bloqueado.");
        if (createdById == Guid.Empty)
            throw new BusinessRuleException(ErrorCodes.BlockInvalidData, "O responsável pelo bloqueio é obrigatório.");

        TargetType = targetType;
        BuildingId = targetType == BlockTargetType.Building ? targetId : null;
        RoomId = targetType == BlockTargetType.Room ? targetId : null;
        DeskId = targetType == BlockTargetType.Desk ? targetId : null;
        Period = period ?? throw new ArgumentNullException(nameof(period));
        Reason = RequireReason(reason);
        CreatedById = createdById;
    }

    public static Block For(BlockTargetType targetType, Guid targetId, TimeRange period, string? reason, Guid createdById)
        => new(targetType, targetId, period, reason, createdById);

    public Guid TargetId => BuildingId ?? RoomId ?? DeskId!.Value;
    public DateTime EffectiveEnd => EndedAt is { } ended && ended < Period.End ? ended : Period.End;

    public bool IsActiveAt(DateTime utcNow) => EffectiveEnd > utcNow;

    public bool Overlaps(TimeRange period) => Period.Start < period.End && period.Start < EffectiveEnd;

    public bool Affects(ResourceLocation resource) => TargetType switch
    {
        BlockTargetType.Building => resource.BuildingId == BuildingId,
        BlockTargetType.Room => resource.RoomId == RoomId,
        BlockTargetType.Desk => resource.Type == ResourceType.Desk && resource.Id == DeskId,
        _ => false
    };

    /// <summary>Um bloqueio futuro encerrado deixa de valer por completo.</summary>
    public void End(Guid managerId, DateTime utcNow)
    {
        if (managerId == Guid.Empty)
            throw new BusinessRuleException(ErrorCodes.BlockInvalidData, "O responsável pelo encerramento é obrigatório.");
        if (!IsActiveAt(utcNow))
            throw new BusinessRuleException(ErrorCodes.BlockAlreadyEnded, "Este bloqueio já terminou.");

        EndedAt = utcNow;
        EndedById = managerId;
        Touch();
    }

    private static string RequireReason(string? reason)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new BusinessRuleException(ErrorCodes.BlockInvalidData, "Informe o motivo do bloqueio.");
        if (trimmed.Length > MaxReasonLength)
            throw new BusinessRuleException(ErrorCodes.BlockInvalidData, $"O motivo deve ter no máximo {MaxReasonLength} caracteres.", MaxReasonLength);
        return trimmed;
    }
}
