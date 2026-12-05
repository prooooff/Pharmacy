using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application;

namespace Pharmacy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, string contentRoot)
    {
        services.AddDbContext<PharmacyDbContext>((provider, options) =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var connectionString = config.GetConnectionString("Pharmacy")
                ?? throw new InvalidOperationException("ConnectionStrings:Pharmacy is required.");
            options.UseNpgsql(connectionString);
        });
        services.AddOptions<FileStorageSettings>().BindConfiguration("FileStorage")
            .PostConfigure(settings => settings.RootPath = Path.GetFullPath(settings.RootPath, contentRoot));
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IMedicineRepository, MedicineRepository>();
        services.AddScoped<IAttachmentRepository, AttachmentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICategoryQueries, CategoryQueries>();
        services.AddScoped<IMedicineQueries, MedicineQueries>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IMedicineNotification, LoggingMedicineNotification>();
        return services;
    }
}
