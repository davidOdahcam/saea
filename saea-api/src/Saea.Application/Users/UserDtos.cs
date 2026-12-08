using Saea.Domain.Enums;

namespace Saea.Application.Users;

public sealed record UserResponse(Guid Id, string FullName, string Email, UserRole Role, Guid? BuildingId, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt);

public sealed record UserListQuery(string? Q, UserRole? Role, bool? Active, int Page = 1, int PageSize = 20);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record CreateUserRequest(string FullName, string Email, string Password, UserRole Role, Guid? BuildingId = null);

public sealed record UpdateUserRequest(string FullName, UserRole Role, Guid? BuildingId = null);

public sealed record ResetPasswordRequest(string Password);
