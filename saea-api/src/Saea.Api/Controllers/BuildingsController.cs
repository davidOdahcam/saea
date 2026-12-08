using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Saea.Application.Buildings;
using Saea.Application.Reservations;

namespace Saea.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/buildings")]
public class BuildingsController(IBuildingAppService buildings, IAvailabilityAppService availability) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BuildingResponse>>> List(CancellationToken ct)
        => Ok(await buildings.ListAsync(ct));

    [HttpGet("{buildingId:guid}/floors")]
    public async Task<ActionResult<IReadOnlyList<FloorResponse>>> Floors(Guid buildingId, CancellationToken ct)
        => Ok(await buildings.ListFloorsAsync(buildingId, ct));

    [HttpGet("{buildingId:guid}/floors/{floorId:guid}/resources")]
    public async Task<ActionResult<FloorResourcesResponse>> Resources(Guid buildingId, Guid floorId, CancellationToken ct)
        => Ok(await buildings.GetFloorResourcesAsync(buildingId, floorId, ct));

    [HttpPost("{buildingId:guid}/floors/{floorId:guid}/availability")]
    public async Task<ActionResult<FloorAvailabilityResponse>> Availability(Guid buildingId, Guid floorId, AvailabilityRequest request, CancellationToken ct)
        => Ok(await availability.GetFloorAvailabilityAsync(buildingId, floorId, request, ct));
}
