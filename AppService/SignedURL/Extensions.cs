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
        }).AddCallCredentials((context, metadata) =>
        {
            // Add API key to every gRPC call
            metadata.Add("x-api-key", configuration["StorageService:ApiKey"]!);
            return Task.CompletedTask;
        })
        .ConfigurePrimaryHttpMessageHandler(() =>
{
            var handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback =
            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
            return handler;
        });
        services.AddScoped<IUploadService, UploadService>();
        return services;
    }
}


