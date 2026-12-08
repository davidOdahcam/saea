using Microsoft.EntityFrameworkCore;
using Saea.Domain.Common;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class UserRepository(SaeaDbContext db) : Repository<User>(db), IUserRepository
{
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default)
        => Set.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default)
        => Set.AnyAsync(u => u.Email == normalizedEmail, ct);

    public async Task<PagedResult<User>> SearchAsync(UserSearch search, CancellationToken ct = default)
    {
        var query = Set.AsNoTracking();

        var text = search.Query?.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            var lower = text.ToLowerInvariant();
            query = query.Where(u => u.FullName.Contains(text) || u.Email.Contains(lower));
        }
        if (search.Role is { } role)
            query = query.Where(u => u.Role == role);
        if (search.IsActive is { } active)
            query = query.Where(u => u.IsActive == active);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.FullName).ThenBy(u => u.Email)
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .ToListAsync(ct);

        return new PagedResult<User>(items, total, search.Page, search.PageSize);
    }
}
