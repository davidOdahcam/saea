namespace Saea.Domain.Repositories;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default);

    /// <summary>
    /// Liberada ao fim da transação corrente. Operações que pedem a mesma trava são executadas uma de
    /// cada vez, mesmo em requisições simultâneas.
    /// </summary>
    Task AcquireLockAsync(string name, CancellationToken ct = default);
}
