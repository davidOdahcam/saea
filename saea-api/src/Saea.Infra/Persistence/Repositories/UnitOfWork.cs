using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Repositories;

namespace Saea.Infra.Persistence.Repositories;

public class UnitOfWork(SaeaDbContext db) : IUnitOfWork
{
    private static readonly int[] DuplicateKeyErrors = [2601, 2627];
    private const int LockTimeoutMilliseconds = 10_000;

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(ErrorCodes.ConcurrentChange, "Os dados foram alterados por outra pessoa enquanto você trabalhava. Atualize a página e tente de novo.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && DuplicateKeyErrors.Contains(sql.Number))
        {
            throw new ConflictException(ErrorCodes.DuplicateRecord, "Já existe um registro com estes dados.");
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = await operation(ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task AcquireLockAsync(string name, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A trava exige uma transação ativa (ExecuteInTransactionAsync).");

        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await db.Database.ExecuteSqlRawAsync(
            "EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = @timeout",
            [result, new SqlParameter("@resource", name), new SqlParameter("@timeout", LockTimeoutMilliseconds)],
            ct);

        if ((int)result.Value < 0)
            throw new ConflictException(ErrorCodes.Busy, "Há muitas solicitações simultâneas para este recurso. Tente novamente em instantes.");
    }
}
