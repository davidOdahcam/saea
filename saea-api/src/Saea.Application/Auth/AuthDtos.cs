using Saea.Domain.Enums;

namespace Saea.Application.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record RegisterRequest(string FullName, string Email, string Password);

public sealed record ForgotPasswordRequest(string Email);

public sealed record NewPasswordRequest(string Token, string Password);

public sealed record AuthenticatedUser(Guid Id, string FullName, string Email, UserRole Role);

public sealed record LoginResponse(string Token, DateTime ExpiresAtUtc, AuthenticatedUser User);
