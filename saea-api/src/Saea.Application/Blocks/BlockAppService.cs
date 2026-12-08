using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Application.Common.Security;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications;
using Saea.Application.Reservations;
using Saea.Domain.Blocks;
using Saea.Domain.Blocks.Entities;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Application.Blocks;

public interface IBlockAppService
{
    Task<BlockResponse> CreateAsync(CreateBlockRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<BlockResponse>> ListAsync(bool includeExpired, CancellationToken ct = default);
    Task<BlockResponse> EndAsync(Guid blockId, CancellationToken ct = default);
    Task<IReadOnlyList<ManagedReservationResponse>> PreviewAffectedAsync(BlockScopeRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ManagedReservationResponse>> ListAffectedAsync(Guid blockId, CancellationToken ct = default);
    Task<AffectedReservationsResult> ResolveAffectedAsync(Guid blockId, CancellationToken ct = default);
}

public sealed class BlockAppService(
    IBlockRepository blocks,
    IReservationRepository reservations,
    IBuildingRepository buildings,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IManagementScopeProvider scopes,
    IDateTimeProvider clock,
    IReservationNotifier notifier,
    IValidator<CreateBlockRequest> createValidator,
    IValidator<BlockScopeRequest> scopeValidator,
    IOptions<ReservationPolicySettings> settings,
    ILogger<BlockAppService> logger) : IBlockAppService
{
    private AttendancePolicy Attendance => settings.Value.Attendance;

    public async Task<BlockResponse> CreateAsync(CreateBlockRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var managerId = currentUser.RequireUserId();
        await EnsureTargetInScopeAsync(request.TargetType, request.TargetId, ct);

        var now = clock.UtcNow;
        var period = new TimeRange(AsUtc(request.Start), AsUtc(request.End));
        if (period.End <= now)
            throw new BusinessRuleException(ErrorCodes.BlockInvalidData, "O bloqueio precisa terminar no futuro.");

        var block = Block.For(request.TargetType, request.TargetId, period, request.Reason, managerId);
        blocks.Add(block);
        await unitOfWork.SaveChangesAsync(ct);
        logger.BlockCreated(block.Id, managerId, block.TargetType, block.TargetId, period.Start, period.End);

        return await GetResponseAsync(block.Id, now, ct);
    }

    public async Task<IReadOnlyList<BlockResponse>> ListAsync(bool includeExpired, CancellationToken ct = default)
    {
        var scope = await scopes.GetAsync(ct);
        var now = clock.UtcNow;
        return (await blocks.ListDetailsAsync(now, includeExpired, scope.BuildingId, ct)).Select(details => ToResponse(details, now)).ToList();
    }

    public async Task<BlockResponse> EndAsync(Guid blockId, CancellationToken ct = default)
    {
        var managerId = currentUser.RequireUserId();
        var block = await FindInScopeAsync(blockId, ct);

        var now = clock.UtcNow;
        block.End(managerId, now);
        await unitOfWork.SaveChangesAsync(ct);
        logger.BlockEnded(blockId, managerId);

        return await GetResponseAsync(blockId, now, ct);
    }

    public async Task<IReadOnlyList<ManagedReservationResponse>> PreviewAffectedAsync(BlockScopeRequest request, CancellationToken ct = default)
    {
        await scopeValidator.ValidateAndThrowAsync(request, ct);
        await EnsureTargetInScopeAsync(request.TargetType, request.TargetId, ct);

        var now = clock.UtcNow;
        var period = new TimeRange(AsUtc(request.Start), AsUtc(request.End));
        var affected = await reservations.ListActiveDetailsInScopeAsync(request.TargetType, request.TargetId, period, now, Attendance, ct);
        return affected.Select(details => details.ToManagedResponse(now, Attendance)).ToList();
    }

    public async Task<IReadOnlyList<ManagedReservationResponse>> ListAffectedAsync(Guid blockId, CancellationToken ct = default)
    {
        var block = await FindInScopeAsync(blockId, ct);
        var now = clock.UtcNow;
        if (EffectivePeriod(block) is not { } period)
            return [];

        var affected = await reservations.ListActiveDetailsInScopeAsync(block.TargetType, block.TargetId, period, now, Attendance, ct);
        return affected.Select(details => details.ToManagedResponse(now, Attendance)).ToList();
    }

    public async Task<AffectedReservationsResult> ResolveAffectedAsync(Guid blockId, CancellationToken ct = default)
    {
        var managerId = currentUser.RequireUserId();
        var block = await FindInScopeAsync(blockId, ct);
        var now = clock.UtcNow;
        if (EffectivePeriod(block) is not { } period)
            return new AffectedReservationsResult(0, 0);

        int revoked = 0, rejected = 0;
        var affected = await reservations.ListActiveInScopeAsync(block.TargetType, block.TargetId, period, now, Attendance, ct);
        var details = (await reservations.ListDetailsByIdsAsync(affected.Select(r => r.Id).ToList(), ct)).ToDictionary(d => d.Reservation.Id);
        foreach (var reservation in affected)
        {
            if (reservation.Status == ReservationStatus.Approved)
            {
                reservation.Revoke(managerId, block.Reason, now);
                revoked++;
            }
            else
            {
                reservation.Reject(managerId, block.Reason, now);
                rejected++;
            }
            notifier.NotifyDecision(details[reservation.Id] with { Reservation = reservation });
        }

        await unitOfWork.SaveChangesAsync(ct);
        foreach (var reservation in affected)
            logger.ReservationDecided(reservation.Id, reservation.Status, managerId);
        logger.BlockAffectedResolved(blockId, managerId, revoked, rejected);
        return new AffectedReservationsResult(revoked, rejected);
    }

    private async Task<Block> FindInScopeAsync(Guid blockId, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(ct);
        var block = await blocks.GetByIdAsync(blockId, ct) ?? throw new NotFoundException(ErrorCodes.BlockNotFound, "Bloqueio não encontrado.");
        scope.EnsureCovers(await TargetBuildingIdAsync(block.TargetType, block.TargetId, ct));
        return block;
    }

    private static TimeRange? EffectivePeriod(Block block)
        => block.EffectiveEnd > block.Period.Start ? new TimeRange(block.Period.Start, block.EffectiveEnd) : null;

    private async Task EnsureTargetInScopeAsync(BlockTargetType type, Guid targetId, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(ct);
        scope.EnsureCovers(await TargetBuildingIdAsync(type, targetId, ct));
    }

    private async Task<Guid> TargetBuildingIdAsync(BlockTargetType type, Guid targetId, CancellationToken ct)
    {
        var buildingId = type switch
        {
            BlockTargetType.Building => await buildings.AnyAsync(b => b.Id == targetId, ct) ? targetId : (Guid?)null,
            BlockTargetType.Room => (await buildings.FindResourceAsync(ResourceType.Room, targetId, ct))?.BuildingId,
            BlockTargetType.Desk => (await buildings.FindResourceAsync(ResourceType.Desk, targetId, ct))?.BuildingId,
            _ => null
        };
        return buildingId ?? throw new NotFoundException(ErrorCodes.BlockTargetNotFound, type switch
        {
            BlockTargetType.Building => "Edifício não encontrado.",
            BlockTargetType.Room => "Sala não encontrada.",
            _ => "Mesa não encontrada."
        });
    }

    private async Task<BlockResponse> GetResponseAsync(Guid blockId, DateTime now, CancellationToken ct)
    {
        var details = await blocks.GetDetailsAsync(blockId, ct)
            ?? throw new NotFoundException(ErrorCodes.BlockNotFound, "Bloqueio não encontrado.");
        return ToResponse(details, now);
    }

    internal static BlockResponse ToResponse(BlockDetails details, DateTime now)
    {
        var block = details.Block;
        return new BlockResponse(
            block.Id,
            block.TargetType,
            block.TargetId,
            details.TargetName,
            details.TargetExternalId,
            details.RoomName,
            details.FloorName,
            details.BuildingId,
            details.BuildingCode,
            details.BuildingName,
            block.Period.Start,
            block.EffectiveEnd,
            block.EndedAt,
            block.Reason,
            block.IsActiveAt(now),
            block.CreatedAt,
            details.CreatedByName);
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
