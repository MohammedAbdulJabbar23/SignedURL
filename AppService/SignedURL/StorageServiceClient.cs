using Grpc.Core;
using StorageService.Protos;

namespace AppService.Services;

public interface IStorageServiceClient
{
    Task<CreatePresignedUrlResponse> CreatePresignedUrlAsync(
        string fileName,
        string contentType,
        long fileSizeBytes,
        string userId,
        string correlationId);
}

public class StorageServiceClient : IStorageServiceClient
{
    private readonly Storage.StorageClient _grpcClient;
    private readonly ILogger<StorageServiceClient> _logger;

    public StorageServiceClient(
        Storage.StorageClient grpcClient,
        ILogger<StorageServiceClient> logger)
    {
        _grpcClient = grpcClient;
        _logger = logger;
    }

    public async Task<CreatePresignedUrlResponse> CreatePresignedUrlAsync(
        string fileName,
        string contentType,
        long fileSizeBytes,
        string userId,
        string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] Calling Storage Service gRPC: CreatePresignedUrl for {FileName}",
            correlationId,
            fileName
        );

        try
        {
            var request = new CreatePresignedUrlRequest
            {
                FileName = fileName,
                ContentType = contentType,
                FileSizeBytes = fileSizeBytes,
                UserId = userId,
                CorrelationId = correlationId
            };

            var response = await _grpcClient.CreatePresignedUrlAsync(
                request,
                deadline: DateTime.UtcNow.AddSeconds(10)
            );

            _logger.LogInformation(
                "[{CorrelationId}] Storage Service gRPC response: Token {Token}",
                correlationId,
                response.UploadToken
            );

            return response;
        }
        catch (RpcException ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] gRPC error calling Storage Service: {Status} - {Detail}",
                correlationId,
                ex.StatusCode,
                ex.Status.Detail
            );
            throw new InvalidOperationException($"Storage service error: {ex.Status.Detail}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] Unexpected error calling Storage Service",
                correlationId
            );
            throw;
        }
    }

}