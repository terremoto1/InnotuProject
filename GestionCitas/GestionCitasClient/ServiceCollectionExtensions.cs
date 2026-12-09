using Microsoft.Extensions.DependencyInjection;

namespace GestionCitasClient;

public static class ServiceCollectionExtensions
{
    /// <summary>Registra ApiService apuntando a la URL base de GestionCitas.</summary>
    public static IServiceCollection AddGestionCitasClient(this IServiceCollection services, string baseUrl)
    {
        services.AddHttpClient<ApiService>(c =>
        {
            c.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(15);
        });
        return services;
    }
}
