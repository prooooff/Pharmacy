using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Infrastructure;
using Xunit;

namespace Pharmacy.Tests.Common;

public abstract class IntegrationTest(PharmacyFactory factory) : IAsyncLifetime
{
    private AsyncServiceScope _scope;
    private HttpClient? _client;

    protected PharmacyFactory Factory { get; } = factory;
    protected HttpClient Client => _client!;
    protected PharmacyDbContext Db => _scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();

    public async Task InitializeAsync()
    {
        _client = Factory.CreateClient();
        _scope = Factory.Services.CreateAsyncScope();
        Factory.Notifications.Clear();
        await SeedAsync();
        await Db.SaveChangesAsync();
    }

    protected abstract Task SeedAsync();

    public async Task DisposeAsync()
    {
        if (_client is null)
        {
            return;
        }

        try
        {
            await Db.Medicines.ExecuteDeleteAsync();
            await Db.Categories.ExecuteDeleteAsync();
        }
        finally
        {
            await _scope.DisposeAsync();
            _client.Dispose();
        }
    }
}
