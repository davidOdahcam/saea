using Mapster;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Security;
using Saea.Application.Common.Settings;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Application.Buildings;

public interface IBuildingAppService
{
    Task<IReadOnlyList<BuildingResponse>> ListAsync(CancellationToken ct = default);
    Task<IReadOnlyList<FloorResponse>> ListFloorsAsync(Guid buildingId, CancellationToken ct = default);
    Task<FloorResourcesResponse> GetFloorResourcesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default);
    Task<IReadOnlyList<BuildingResponse>> ListManagedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CheckInCodeResponse>> ListCheckInCodesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default);
}

public sealed class BuildingAppService(
    IBuildingRepository buildings,
    IFloorRepository floors,
    IManagementScopeProvider scopes,
    IOptions<ReservationPolicySettings> settings) : IBuildingAppService
{
    public async Task<IReadOnlyList<BuildingResponse>> ListAsync(CancellationToken ct = default)
        => (await buildings.ListWithOperatingHoursAsync(ct)).Select(ToResponse).ToList();

    public async Task<IReadOnlyList<BuildingResponse>> ListManagedAsync(CancellationToken ct = default)
    {
        var scope = await scopes.GetAsync(ct);
        return (await buildings.ListWithOperatingHoursAsync(ct)).Where(b => scope.Covers(b.Id)).Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyList<FloorResponse>> ListFloorsAsync(Guid buildingId, CancellationToken ct = default)
    {
        await EnsureBuildingExistsAsync(buildingId, ct);
        return (await floors.ListByBuildingAsync(buildingId, ct)).Adapt<List<FloorResponse>>();
    }

    public async Task<FloorResourcesResponse> GetFloorResourcesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default)
    {
        await EnsureBuildingExistsAsync(buildingId, ct);
        var floor = await floors.GetWithResourcesAsync(buildingId, floorId, ct)
            ?? throw new NotFoundException(ErrorCodes.FloorNotFound, "Andar não encontrado neste edifício.");
        return floor.Adapt<FloorResourcesResponse>();
    }

    public async Task<IReadOnlyList<CheckInCodeResponse>> ListCheckInCodesAsync(Guid buildingId, Guid floorId, CancellationToken ct = default)
    {
        var scope = await scopes.GetAsync(ct);
        await EnsureBuildingExistsAsync(buildingId, ct);
        scope.EnsureCovers(buildingId);
        var floor = await floors.GetWithResourcesAsync(buildingId, floorId, ct)
            ?? throw new NotFoundException(ErrorCodes.FloorNotFound, "Andar não encontrado neste edifício.");

        var codes = new List<CheckInCodeResponse>();
        foreach (var room in floor.Rooms)
        {
            if (room.IsReservable)
                codes.Add(new CheckInCodeResponse(room.Id, ResourceType.Room, room.ExternalId, room.Name, room.Name, room.CheckInCode));
            else
                codes.AddRange(room.Desks.Where(d => d.IsReservable)
                    .Select(d => new CheckInCodeResponse(d.Id, ResourceType.Desk, d.ExternalId, d.Name, room.Name, d.CheckInCode)));
        }
        return codes.OrderBy(c => c.Type).ThenBy(c => c.ExternalId, StringComparer.Ordinal).ToList();
    }

    private BuildingResponse ToResponse(Building building)
    {
        var common = settings.Value;
        var policy = new ReservationPolicyResponse(building.SlotMinutes, building.MinAdvanceMinutes, building.MaxAdvanceDays,
            common.MinDurationMinutes, common.MaxDurationMinutes, common.MaxActivePerUser, common.CancellationCutoffMinutes,
            common.CheckInOpensBeforeMinutes, common.CheckInClosesAfterMinutes, common.NoShowLimit, common.NoShowWindowDays, common.SuspensionDays);
        var hours = building.OperatingHours.Where(o => !o.IsClosed).OrderBy(o => o.DayOfWeek).Adapt<List<OperatingHoursResponse>>();
        return new BuildingResponse(building.Id, building.Code, building.Name, policy, hours);
    }

    private async Task EnsureBuildingExistsAsync(Guid buildingId, CancellationToken ct)
    {
        if (!await buildings.AnyAsync(b => b.Id == buildingId, ct))
            throw new NotFoundException(ErrorCodes.BuildingNotFound, "Edifício não encontrado.");
    }
}
