using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Application.Common.Security;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Application.Reservations;

public interface IReservationModerationAppService
{
    Task<IReadOnlyList<ManagedReservationResponse>> ListPendingAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ManagedReservationResponse>> ListApprovedAsync(ApprovedReservationsQuery query, CancellationToken ct = default);
    Task<ManagedReservationResponse> ApproveAsync(Guid reservationId, CancellationToken ct = default);
    Task<ManagedReservationResponse> RejectAsync(Guid reservationId, DecisionRequest request, CancellationToken ct = default);
    Task<ManagedReservationResponse> RevokeAsync(Guid reservationId, DecisionRequest request, CancellationToken ct = default);
}

public sealed class ReservationModerationAppService(
    IReservationRepository reservations,
    IBuildingRepository buildings,
    IBlockRepository blocks,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IManagementScopeProvider scopes,
    IDateTimeProvider clock,
    IReservationNotifier notifier,
    IValidator<DecisionRequest> decisionValidator,
    IValidator<ApprovedReservationsQuery> approvedQueryValidator,
    IOptions<ReservationPolicySettings> settings,
    ILogger<ReservationModerationAppService> logger) : IReservationModerationAppService
{
    private AttendancePolicy Attendance => settings.Value.Attendance;

    public async Task<IReadOnlyList<ManagedReservationResponse>> ListPendingAsync(CancellationToken ct = default)
    {
        var scope = await scopes.GetAsync(ct);
        var now = clock.UtcNow;
        return (await reservations.ListPendingDetailsAsync(now, scope.BuildingId, ct)).Select(details => details.ToManagedResponse(now, Attendance)).ToList();
    }

    public async Task<IReadOnlyList<ManagedReservationResponse>> ListApprovedAsync(ApprovedReservationsQuery query, CancellationToken ct = default)
    {
        await approvedQueryValidator.ValidateAndThrowAsync(query, ct);
        var scope = await scopes.GetAsync(ct);
        var now = clock.UtcNow;
        var details = await reservations.ListApprovedDetailsAsync(now, AsUtc(query.From), AsUtc(query.To), scope.BuildingId, ct);
        return details.Select(d => d.ToManagedResponse(now, Attendance)).ToList();
    }

    public Task<ManagedReservationResponse> ApproveAsync(Guid reservationId, CancellationToken ct = default)
        => DecideAsync(reservationId, async (reservation, managerId, now) =>
        {
            if (reservation.StatusAt(now, Attendance) == ReservationStatus.Pending)
                await EnsureNotBlockedAsync(reservation, ct);
            reservation.Approve(managerId, now);
        }, ct);

    public async Task<ManagedReservationResponse> RejectAsync(Guid reservationId, DecisionRequest request, CancellationToken ct = default)
    {
        await decisionValidator.ValidateAndThrowAsync(request, ct);
        return await DecideAsync(reservationId, (reservation, managerId, now) => Run(() => reservation.Reject(managerId, request.Reason, now)), ct);
    }

    public async Task<ManagedReservationResponse> RevokeAsync(Guid reservationId, DecisionRequest request, CancellationToken ct = default)
    {
        await decisionValidator.ValidateAndThrowAsync(request, ct);
        return await DecideAsync(reservationId, (reservation, managerId, now) => Run(() => reservation.Revoke(managerId, request.Reason, now)), ct);
    }

    private async Task<ManagedReservationResponse> DecideAsync(Guid reservationId, Func<Reservation, Guid, DateTime, Task> decide, CancellationToken ct)
    {
        var managerId = currentUser.RequireUserId();
        var scope = await scopes.GetAsync(ct);
        var reservation = await reservations.GetByIdAsync(reservationId, ct)
            ?? throw new NotFoundException(ErrorCodes.ReservationNotFound, "Reserva não encontrada.");
        var details = await reservations.GetDetailsAsync(reservationId, ct)
            ?? throw new NotFoundException(ErrorCodes.ReservationNotFound, "Reserva não encontrada.");
        scope.EnsureCovers(details.Resource.BuildingId);

        var now = clock.UtcNow;
        await decide(reservation, managerId, now);

        details = details with { Reservation = reservation };
        notifier.NotifyDecision(details);

        await unitOfWork.SaveChangesAsync(ct);
        logger.ReservationDecided(reservation.Id, reservation.Status, managerId);
        return details.ToManagedResponse(now, Attendance);
    }

    private async Task EnsureNotBlockedAsync(Reservation reservation, CancellationToken ct)
    {
        var resource = await buildings.FindResourceAsync(reservation.ResourceType, reservation.ResourceId, ct)
            ?? throw new NotFoundException(ErrorCodes.ResourceNotFound, "O recurso da reserva não foi encontrado.");
        var block = await blocks.FindAffectingAsync(resource, reservation.Period, ct);
        if (block is not null)
            throw new BusinessRuleException(ErrorCodes.ReservationBlocked,
                $"Não é possível aprovar: o recurso está bloqueado nesse período ({block.Reason}). Rejeite o pedido ou encerre o bloqueio.");
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }

    /// <summary>Datas da query string sem fuso são tratadas como UTC.</summary>
    private static DateTime? AsUtc(DateTime? value) => value?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value!.Value, DateTimeKind.Utc)
    };
}
