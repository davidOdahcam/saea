using Saea.Domain.Common;
using Saea.Domain.Repositories;
using Saea.Domain.Users.Entities;

namespace Saea.Domain.Users.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<PagedResult<User>> SearchAsync(UserSearch search, CancellationToken ct = default);
}
