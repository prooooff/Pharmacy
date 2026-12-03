using Pharmacy.Domain;

namespace Pharmacy.Application;

public interface IMedicineNotification
{
    Task CreatedAsync(MedicineId id, string title, CancellationToken ct);
}

public interface IFileStorage
{
    Task StoreAsync(string path, Stream content, CancellationToken ct);
    Task DeleteAsync(string path, CancellationToken ct);
}
