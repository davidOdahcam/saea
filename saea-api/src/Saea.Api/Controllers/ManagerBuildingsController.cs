using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Saea.Application.Buildings;

namespace Saea.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager,Admin")]
[Route("api/manager/buildings")]
public class ManagerBuildingsController(IBuildingAppService buildings) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BuildingResponse>>> List(CancellationToken ct)
        => Ok(await buildings.ListManagedAsync(ct));

    [HttpGet("{buildingId:guid}/floors/{floorId:guid}/check-in-codes")]
    public async Task<ActionResult<IReadOnlyList<CheckInCodeResponse>>> CheckInCodes(Guid buildingId, Guid floorId, CancellationToken ct)
        => Ok(await buildings.ListCheckInCodesAsync(buildingId, floorId, ct));
}
