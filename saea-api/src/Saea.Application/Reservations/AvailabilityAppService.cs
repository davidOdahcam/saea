using FluentValidation;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Settings;
using Saea.Domain.Blocks.Repositories;
using Saea.Domain.Buildings;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Repositories;

namespace Saea.Application.Reservations;

public interface IAvailabilityAppService
{
    Task<FloorAvailabilityResponse> GetFloorAvailabilityAsync(Guid buildingId, Guid floorId, AvailabilityRequest request, CancellationToken ct = default);
}

public sealed class AvailabilityAppService(
    IBuildingRepository buildings,
    IFloorRepository floors,
    IReservationRepository reservations,
    IBlockRepository blocks,
    ReservationPeriodRules periodRules,
    IDateTimeProvider clock,
    IOptions<ReservationPolicySettings> settings,
    IValidator<AvailabilityRequest> validator) : IAvailabilityAppService
{
    public async Task<FloorAvailabilityResponse> GetFloorAvailabilityAsync(Guid buildingId, Guid floorId, AvailabilityRequest request, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var building = await buildings.GetWithOperatingHoursAsync(buildingId, ct)
            ?? throw new NotFoundException(ErrorCodes.BuildingNotFound, "Edifício não encontrado.");
        var floor = await floors.GetWithResourcesAsync(buildingId, floorId, ct)
            ?? throw new NotFoundException(ErrorCodes.FloorNotFound, "Andar não encontrado neste edifício.");
        var period = periodRules.Validate(building, request.Start, request.DurationMinutes);

        var occupied = await reservations.ListOccupiedResourceIdsAsync(floor.Id, period, clock.UtcNow, settings.Value.Attendance, ct);
        var floorBlocks = await blocks.ListOverlappingForFloorAsync(building.Id, floor.Id, period, ct);
        var resources = ReservableUnits(building, floor)
            .Select(unit =>
            {
                var reason = floorBlocks.Any(block => block.Affects(unit.Location)) ? UnavailableReason.Blocked
                    : occupied.Contains(unit.Response.Id) ? UnavailableReason.Reserved
                    : (UnavailableReason?)null;
                return unit.Response with { Available = reason is null, Reason = reason };
            })
            .OrderBy(unit => unit.ExternalId, StringComparer.Ordinal)
            .ToList();

        return new FloorAvailabilityResponse(floor.Id, period.Start, period.End, resources);
    }

    private static IEnumerable<(ResourceAvailabilityResponse Response, ResourceLocation Location)> ReservableUnits(Building building, Floor floor)
    {
        foreach (var room in floor.Rooms)
        {
            if (room.IsReservable)
            {
                yield return (new(room.Id, ResourceType.Room, room.ExternalId, room.Name, room.Id, room.Name, room.Capacity, Available: true),
                    new(room.Id, ResourceType.Room, room.ExternalId, room.Name, true, room.Id, room.Name, floor.Id, floor.Name, building.Id, building.Code, building.Name));
                continue;
            }

            foreach (var desk in room.Desks.Where(d => d.IsReservable))
                yield return (new(desk.Id, ResourceType.Desk, desk.ExternalId, desk.Name, room.Id, room.Name, Capacity: null, Available: true),
                    new(desk.Id, ResourceType.Desk, desk.ExternalId, desk.Name, true, room.Id, room.Name, floor.Id, floor.Name, building.Id, building.Code, building.Name));
        }
    }
}
