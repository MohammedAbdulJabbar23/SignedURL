using Microsoft.Extensions.DependencyInjection;
using AppService.Services;

namespace AppService.Extensions;

public static partial class ServiceCollectionExtensions
{
    public static IServiceCollection AddSignedUrl(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IStorageServiceClient, StorageServiceClient>();
        
        var grpcUrl = configuration["StorageService:GrpcUrl"] ?? "http://localhost:8081";

        services.AddGrpcClient<StorageService.Protos.Storage.StorageClient>(options =>
        {
            options.Address = new Uri(grpcUrl);
        });
        services.AddScoped<IUploadService, UploadService>();
        return services;
    }
}


