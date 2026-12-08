using Microsoft.EntityFrameworkCore;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class PasswordResetTokenRepository(SaeaDbContext db) : Repository<PasswordResetToken>(db), IPasswordResetTokenRepository
{
    public Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default)
        => Set.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task<IReadOnlyList<PasswordResetToken>> ListValidAsync(Guid userId, DateTime utcNow, CancellationToken ct = default)
        => await Set.Where(t => t.UserId == userId && t.UsedAt == null && t.ExpiresAt > utcNow).ToListAsync(ct);

    public Task<DateTime?> LastRequestedAtAsync(Guid userId, CancellationToken ct = default)
        => Set.Where(t => t.UserId == userId).MaxAsync(t => (DateTime?)t.CreatedAt, ct);
}
