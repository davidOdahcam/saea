using Saea.Domain.Repositories;
using Saea.Domain.Users.Entities;

namespace Saea.Domain.Users.Repositories;

public interface IPasswordResetTokenRepository : IRepository<PasswordResetToken>
{
    Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<PasswordResetToken>> ListValidAsync(Guid userId, DateTime utcNow, CancellationToken ct = default);
    Task<DateTime?> LastRequestedAtAsync(Guid userId, CancellationToken ct = default);
}
