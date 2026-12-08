using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Saea.Application.Reservations;

namespace Saea.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager,Admin")]
[Route("api/manager/reservations")]
public class ManagerReservationsController(IReservationModerationAppService moderation) : ControllerBase
{
    [HttpGet("pending")]
    public async Task<ActionResult<IReadOnlyList<ManagedReservationResponse>>> Pending(CancellationToken ct)
        => Ok(await moderation.ListPendingAsync(ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ManagedReservationResponse>>> Approved([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
        => Ok(await moderation.ListApprovedAsync(new ApprovedReservationsQuery(from, to), ct));

    [HttpPost("{id:guid}/approve")]
    public async Task<ActionResult<ManagedReservationResponse>> Approve(Guid id, CancellationToken ct)
        => Ok(await moderation.ApproveAsync(id, ct));

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<ManagedReservationResponse>> Reject(Guid id, DecisionRequest request, CancellationToken ct)
        => Ok(await moderation.RejectAsync(id, request, ct));

    [HttpPost("{id:guid}/revoke")]
    public async Task<ActionResult<ManagedReservationResponse>> Revoke(Guid id, DecisionRequest request, CancellationToken ct)
        => Ok(await moderation.RevokeAsync(id, request, ct));
}
