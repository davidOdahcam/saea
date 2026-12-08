using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Application.Common.Settings;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Application.Reservations;

public interface IReservationAppService
{
    Task<ReservationResponse> CreateAsync(CreateReservationRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationResponse>> ListMineAsync(CancellationToken ct = default);
    Task<ReservationResponse> CancelAsync(Guid reservationId, CancellationToken ct = default);
    Task<ReservationResponse> CheckInAsync(CheckInRequest request, CancellationToken ct = default);
    Task<AttendanceStandingResponse> GetStandingAsync(CancellationToken ct = default);
}

public sealed class ReservationAppService(
    IReservationRepository reservations,
    IBuildingRepository buildings,
    IBlockRepository blocks,
    IUnitOfWork unitOfWork,
    ReservationPeriodRules periodRules,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IOptions<ReservationPolicySettings> settings,
    IValidator<CreateReservationRequest> createValidator,
    IValidator<CheckInRequest> checkInValidator,
    ILogger<ReservationAppService> logger) : IReservationAppService
{
    private ReservationPolicySettings Policy => settings.Value;

    public async Task<ReservationResponse> CreateAsync(CreateReservationRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);
        var userId = currentUser.RequireUserId();
        await EnsureNotSuspendedAsync(userId, ct);

        var resource = await buildings.FindResourceAsync(request.ResourceType, request.ResourceId, ct)
            ?? throw new NotFoundException(ErrorCodes.ResourceNotFound,
                request.ResourceType == ResourceType.Room ? "Sala não encontrada." : "Mesa não encontrada.");
        if (!resource.IsReservableUnit)
            throw new BusinessRuleException(ErrorCodes.ResourceNotReservable, resource.Type == ResourceType.Room
                ? "Esta sala não aceita reservas."
                : "Esta mesa não aceita reservas. Em salas reservadas inteiras, reserve a sala.");

        var building = await buildings.GetWithOperatingHoursAsync(resource.BuildingId, ct)
            ?? throw new NotFoundException(ErrorCodes.BuildingNotFound, "Edifício não encontrado.");
        var period = periodRules.Validate(building, request.Start, request.DurationMinutes);
        var reservation = resource.Type == ResourceType.Room
            ? Reservation.ForRoom(userId, resource.Id, period, request.Notes)
            : Reservation.ForDesk(userId, resource.Id, period, request.Notes);

        var response = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await unitOfWork.AcquireLockAsync(UserLock(userId), token);
            await unitOfWork.AcquireLockAsync(ResourceLock(resource.Type, resource.Id), token);

            var block = await blocks.FindAffectingAsync(resource, period, token);
            if (block is not null)
                throw new BusinessRuleException(ErrorCodes.ReservationBlocked, $"Este recurso está bloqueado nesse período: {block.Reason}");

            var now = clock.UtcNow;
            if (await reservations.CountActiveByUserAsync(userId, now, Policy.Attendance, token) >= Policy.MaxActivePerUser)
                throw new BusinessRuleException(ErrorCodes.ReservationLimitReached,
                    $"Você já tem {Policy.MaxActivePerUser} reservas ativas, o máximo permitido. Cancele uma delas ou aguarde o término para pedir outra.",
                    Policy.MaxActivePerUser);
            if (await reservations.HasConflictAsync(resource.Type, resource.Id, period, now, Policy.Attendance, token))
                throw new ConflictException(ErrorCodes.ReservationConflict,
                    "Este recurso já está reservado em parte desse horário. Escolha outro horário ou outro recurso.");

            reservations.Add(reservation);
            await unitOfWork.SaveChangesAsync(token);
            return ToResponse(reservation, resource, now);
        }, ct);

        logger.ReservationRequested(reservation.Id, userId, resource.Type, resource.Id, period.Start, period.End);
        return response;
    }

    public async Task<IReadOnlyList<ReservationResponse>> ListMineAsync(CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        var now = clock.UtcNow;
        var details = await reservations.ListDetailsByUserAsync(userId, ct);
        return details.Select(d => ToResponse(d.Reservation, d.Resource, now)).ToList();
    }

    public async Task<ReservationResponse> CancelAsync(Guid reservationId, CancellationToken ct = default)
    {
        var userId = currentUser.RequireUserId();
        var reservation = await reservations.GetByIdAsync(reservationId, ct)
            ?? throw new NotFoundException(ErrorCodes.ReservationNotFound, "Reserva não encontrada.");

        var now = clock.UtcNow;
        reservation.Cancel(userId, now, Policy.CancellationCutoff);
        await unitOfWork.SaveChangesAsync(ct);
        logger.ReservationCancelled(reservation.Id, userId);

        var resource = await buildings.FindResourceAsync(reservation.ResourceType, reservation.ResourceId, ct)
            ?? throw new NotFoundException(ErrorCodes.ResourceNotFound, "O recurso da reserva não foi encontrado.");
        return ToResponse(reservation, resource, now);
    }

    public async Task<ReservationResponse> CheckInAsync(CheckInRequest request, CancellationToken ct = default)
    {
        await checkInValidator.ValidateAndThrowAsync(request, ct);
        var userId = currentUser.RequireUserId();
        var resource = await buildings.FindResourceByCheckInCodeAsync(request.Code.Trim(), ct)
            ?? throw new NotFoundException(ErrorCodes.CheckInCodeNotFound,
                "QR Code não reconhecido. Confira se ele está afixado em uma sala ou mesa da biblioteca.");

        var now = clock.UtcNow;
        var candidates = await reservations.ListUnfinishedForCheckInAsync(userId, resource.Type, resource.Id, now, ct);
        var reservation = ChooseForCheckIn(candidates, now)
            ?? throw new BusinessRuleException(ErrorCodes.CheckInNoReservation,
                $"Você não tem reserva de {resource.Name} para agora. O check-in vale para a sua reserva aprovada, " +
                $"de {Policy.CheckInOpensBeforeMinutes} minutos antes até {Policy.CheckInClosesAfterMinutes} minutos depois do início.");

        reservation.CheckIn(userId, now, Policy.Attendance, clock.BusinessTimeZone);
        await unitOfWork.SaveChangesAsync(ct);
        logger.ReservationCheckedIn(reservation.Id, userId);
        return ToResponse(reservation, resource, now);
    }

    public async Task<AttendanceStandingResponse> GetStandingAsync(CancellationToken ct = default)
    {
        var standing = await StandingOfAsync(currentUser.RequireUserId(), clock.UtcNow, ct);
        return new AttendanceStandingResponse(standing.RecentNoShows, Policy.NoShowLimit, Policy.NoShowWindowDays, Policy.SuspensionDays, standing.SuspendedUntil);
    }

    /// <summary>
    /// Entre as reservas do usuário para o recurso, a que está na janela de check-in e ainda sem ele;
    /// senão, a que está na janela; senão, a mais próxima, para que o domínio explique por que o
    /// check-in não é possível (antes da janela, depois dela, pendente ou já feito).
    /// </summary>
    private Reservation? ChooseForCheckIn(IReadOnlyList<Reservation> candidates, DateTime now)
    {
        var inWindow = candidates.Where(r => Policy.Attendance.CheckInWindow(r.Period).Contains(now)).ToList();
        return inWindow.FirstOrDefault(r => r.CheckedInAt is null) ?? inWindow.FirstOrDefault() ?? candidates.FirstOrDefault();
    }

    private async Task EnsureNotSuspendedAsync(Guid userId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var standing = await StandingOfAsync(userId, now, ct);
        if (standing.SuspendedUntil is not { } until || until <= now)
            return;

        logger.ReservationRefusedBySuspension(userId, until, standing.RecentNoShows);
        var localUntil = TimeZoneInfo.ConvertTimeFromUtc(until, clock.BusinessTimeZone).ToString("dd/MM 'às' HH:mm");
        throw new BusinessRuleException(ErrorCodes.UserSuspended,
            $"Suas novas reservas estão suspensas até {localUntil}, por {standing.RecentNoShows} não comparecimentos nos últimos {Policy.NoShowWindowDays} dias.",
            localUntil, standing.RecentNoShows);
    }

    private async Task<AttendanceStanding> StandingOfAsync(Guid userId, DateTime now, CancellationToken ct)
    {
        var attendance = Policy.Attendance;
        var noShows = await reservations.ListNoShowTimesAsync(userId, now - attendance.NoShowWindow, now, attendance, ct);
        return AttendanceStanding.Evaluate(noShows, now, attendance);
    }

    private static string UserLock(Guid userId) => $"reservation:user:{userId}";

    private static string ResourceLock(ResourceType type, Guid resourceId) => $"reservation:{type.ToString().ToLowerInvariant()}:{resourceId}";

    private ReservationResponse ToResponse(Reservation reservation, ResourceLocation resource, DateTime now)
    {
        var checkInWindow = Policy.Attendance.CheckInWindow(reservation.Period);
        return new ReservationResponse(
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
            reservation.StatusAt(now, Policy.Attendance),
            reservation.Notes,
            reservation.DecisionReason,
            reservation.DecidedAt,
            reservation.CreatedAt,
            reservation.CanBeCancelledAt(now, Policy.CancellationCutoff),
            reservation.CheckedInAt,
            checkInWindow.Start,
            checkInWindow.End);
    }
}
