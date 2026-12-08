using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Saea.Domain.Common;
using Saea.Domain.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class Repository<T>(SaeaDbContext db) : IRepository<T> where T : Entity
{
    protected SaeaDbContext Db { get; } = db;
    protected DbSet<T> Set => Db.Set<T>();

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Set.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => Set.AnyAsync(predicate, ct);

    public void Add(T entity) => Set.Add(entity);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
}
