using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Saea.Application.Blocks;
using Saea.Application.Reservations;

namespace Saea.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager,Admin")]
[Route("api/manager/blocks")]
public class ManagerBlocksController(IBlockAppService blocks) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BlockResponse>> Create(CreateBlockRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await blocks.CreateAsync(request, ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BlockResponse>>> List([FromQuery] bool includeExpired, CancellationToken ct)
        => Ok(await blocks.ListAsync(includeExpired, ct));

    [HttpPost("{id:guid}/end")]
    public async Task<ActionResult<BlockResponse>> End(Guid id, CancellationToken ct)
        => Ok(await blocks.EndAsync(id, ct));

    [HttpPost("preview")]
    public async Task<ActionResult<IReadOnlyList<ManagedReservationResponse>>> Preview(BlockScopeRequest request, CancellationToken ct)
        => Ok(await blocks.PreviewAffectedAsync(request, ct));

    [HttpGet("{id:guid}/affected-reservations")]
    public async Task<ActionResult<IReadOnlyList<ManagedReservationResponse>>> Affected(Guid id, CancellationToken ct)
        => Ok(await blocks.ListAffectedAsync(id, ct));

    [HttpPost("{id:guid}/affected-reservations/resolve")]
    public async Task<ActionResult<AffectedReservationsResult>> ResolveAffected(Guid id, CancellationToken ct)
        => Ok(await blocks.ResolveAffectedAsync(id, ct));
}
