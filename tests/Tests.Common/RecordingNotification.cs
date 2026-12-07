using System.Collections.Concurrent;
using Pharmacy.Application;
using Pharmacy.Domain;

namespace Pharmacy.Tests.Common;

public sealed class RecordingNotification : IMedicineNotification
{
    private readonly ConcurrentQueue<MedicineCreated> _sent = new();

    public IReadOnlyList<MedicineCreated> Sent => _sent.ToArray();

    public Task CreatedAsync(MedicineId id, string title, CancellationToken ct)
    {
        _sent.Enqueue(new MedicineCreated(id, title));
        return Task.CompletedTask;
    }

    public void Clear() => _sent.Clear();
}

public sealed record MedicineCreated(MedicineId Id, string Title);
