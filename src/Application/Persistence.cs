using LanguageExt;
using Pharmacy.Domain;

namespace Pharmacy.Application;

public interface ICategoryRepository
{
    Task<bool> NameExistsAsync(string name, CancellationToken ct);
    Task<IReadOnlyList<CategoryId>> FindMissingAsync(IReadOnlyList<CategoryId> ids, CancellationToken ct);
    void Add(Category category);
}

public interface IMedicineRepository
{
    Task<Option<Medicine>> FindAsync(MedicineId id, CancellationToken ct);
    Task<bool> TitleExistsAsync(string title, MedicineId? excluding, CancellationToken ct);
    void Add(Medicine medicine);
    void Remove(Medicine medicine);
}

public interface IAttachmentRepository
{
    void Add(Attachment attachment);
}

public interface IUnitOfWork
{
    Task SaveAsync(CancellationToken ct);

    Task<Either<TError, TResult>> InTransactionAsync<TError, TResult>(
        Func<Task<Either<TError, TResult>>> operation, CancellationToken ct);
}

public interface ICategoryQueries
{
    Task<Option<Category>> FindAsync(CategoryId id, CancellationToken ct);
}

public interface IMedicineQueries
{
    Task<IReadOnlyList<Medicine>> ListAsync(CancellationToken ct);
}
