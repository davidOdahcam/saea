using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Saea.Application.Common.Interfaces;

namespace Saea.Api.IntegrationTests.Auth;

[ApiController]
[Route("test/auth")]
public class AuthTestController(ICurrentUserService currentUser) : ControllerBase
{
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new { userId = currentUser.RequireUserId(), role = currentUser.Role?.ToString() });

    [Authorize(Roles = "Admin")]
    [HttpGet("admin")]
    public IActionResult AdminOnly() => Ok();
}
