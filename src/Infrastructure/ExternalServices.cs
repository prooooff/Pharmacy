using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pharmacy.Application;
using Pharmacy.Domain;

namespace Pharmacy.Infrastructure;

public sealed class FileStorageSettings
{
    public string RootPath { get; set; } = "App_Data/images";
}

internal sealed class LocalFileStorage(IOptions<FileStorageSettings> settings) : IFileStorage
{
    public async Task StoreAsync(string path, Stream content, CancellationToken ct)
    {
        var destination = Path.Combine(settings.Value.RootPath, path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temporary = $"{destination}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 81920, useAsync: true))
            {
                await content.CopyToAsync(stream, ct);
            }

            File.Move(temporary, destination);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public Task DeleteAsync(string path, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        File.Delete(Path.Combine(settings.Value.RootPath, path));
        return Task.CompletedTask;
    }
}

internal sealed class LoggingMedicineNotification(ILogger<LoggingMedicineNotification> logger) : IMedicineNotification
{
    public Task CreatedAsync(MedicineId id, string title, CancellationToken ct)
    {
        logger.LogInformation("Medicine created: {MedicineId} ({Title})", id.Value, title);
        return Task.CompletedTask;
    }
}
