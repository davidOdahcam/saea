using Saea.Domain.Users.Entities;

namespace Saea.Application.Common.Interfaces;

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    AccessToken Generate(User user);
}
