using Pharmacy.Domain;

namespace Pharmacy.Application;

public abstract record CategoryError
{
    public sealed record AlreadyExists(string Name) : CategoryError;
    public sealed record NotFound(CategoryId Id) : CategoryError;
    public sealed record Unhandled(Exception Cause) : CategoryError;
}

public abstract record MedicineError
{
    public sealed record AlreadyExists(string Title) : MedicineError;
    public sealed record NotFound(MedicineId Id) : MedicineError;
    public sealed record GroupsNotFound(IReadOnlyList<CategoryId> Ids) : MedicineError;
    public sealed record Unhandled(Exception Cause) : MedicineError;
}

public sealed class DuplicateValueException(Exception cause)
    : Exception("A unique value already exists.", cause);
