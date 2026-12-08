using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }

    Guid RequireUserId()
        => UserId ?? throw new UnauthorizedException(ErrorCodes.Unauthenticated, "Você precisa estar autenticado para realizar esta ação.");
}
