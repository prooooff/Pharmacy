using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pharmacy.Application;

namespace Pharmacy.Infrastructure;

internal sealed class UnitOfWork(PharmacyDbContext db) : IUnitOfWork
{
    public async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: CategoryConfiguration.NameIndex or MedicineConfiguration.TitleIndex
        })
        {
            throw new DuplicateValueException(ex);
        }
    }

    public async Task<Either<TError, TResult>> InTransactionAsync<TError, TResult>(
        Func<Task<Either<TError, TResult>>> operation, CancellationToken ct)
    {
        // Disposing an uncommitted transaction also rolls it back if the operation throws.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = await operation();
        if (result.IsRight)
        {
            await transaction.CommitAsync(ct);
        }
        else
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }

        return result;
    }
}
