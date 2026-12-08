using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Saea.Application.Reservations;
using Saea.Domain.Enums;

namespace Saea.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Member))]
[Route("api/reservations")]
public class ReservationsController(IReservationAppService reservations) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ReservationResponse>> Create(CreateReservationRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await reservations.CreateAsync(request, ct));

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<ReservationResponse>>> Mine(CancellationToken ct)
        => Ok(await reservations.ListMineAsync(ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ReservationResponse>> Cancel(Guid id, CancellationToken ct)
        => Ok(await reservations.CancelAsync(id, ct));

    [HttpPost("check-in")]
    public async Task<ActionResult<ReservationResponse>> CheckIn(CheckInRequest request, CancellationToken ct)
        => Ok(await reservations.CheckInAsync(request, ct));

    [HttpGet("mine/standing")]
    public async Task<ActionResult<AttendanceStandingResponse>> Standing(CancellationToken ct)
        => Ok(await reservations.GetStandingAsync(ct));
}
