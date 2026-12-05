using Microsoft.Extensions.Options;

namespace Pharmacy.Api;

public sealed class ApiSettings
{
    public string[] AllowedOrigins { get; set; } = [];
}

internal static class DependencyInjection
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<CommandValidationExceptionHandler>();
        services.AddSwaggerGen();

        services.AddOptions<ApiSettings>().BindConfiguration("Api");
        services.AddCors();
        services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
            .Configure<IOptions<ApiSettings>>((cors, settings) =>
            {
                cors.AddDefaultPolicy(policy => policy.WithOrigins(settings.Value.AllowedOrigins)
                    .AllowAnyHeader().AllowAnyMethod());
            });

        return services;
    }
}
