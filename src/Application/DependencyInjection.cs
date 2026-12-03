using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Pharmacy.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<MedicineWrites>();
        services.AddValidatorsFromAssemblyContaining<ValidationBehaviourMarker>(includeInternalTypes: true);
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssemblyContaining<ValidationBehaviourMarker>();
            config.AddOpenBehavior(typeof(ValidationBehaviour<,>));
        });
        return services;
    }

    private sealed class ValidationBehaviourMarker;
}
