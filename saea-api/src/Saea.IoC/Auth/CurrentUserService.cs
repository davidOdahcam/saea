using Microsoft.AspNetCore.Http;
using Saea.Application.Common.Interfaces;
using Saea.Domain.Enums;

namespace Saea.IoC.Auth;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public Guid? UserId => Guid.TryParse(accessor.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : null;

    public UserRole? Role => Enum.TryParse<UserRole>(accessor.HttpContext?.User.FindFirst("role")?.Value, out var role) ? role : null;

    public bool IsAuthenticated => accessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;
}
