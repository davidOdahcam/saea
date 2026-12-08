using Saea.Domain.Enums;

namespace Saea.Domain.Users;

public sealed record UserSearch(string? Query, UserRole? Role, bool? IsActive, int Page, int PageSize);
