using AppService.Repositories;
using AppService.Services;

namespace AppService.Extensions;

public static partial class ServiceCollectionExtensions
{
    public static IServiceCollection AddProductServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        return services;
    }
}