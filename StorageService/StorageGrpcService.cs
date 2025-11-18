

using Grpc.Core;
using StorageService.Protos;

namespace StorageService.Services;

public class StorageGrpcService : Storage.StorageBase
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IConfiguration _configuration;
    private readonly ISignatureService _signatureService;
    private readonly ILogger<StorageGrpcService> _logger;
    public StorageGrpcService(ISignatureService signatureService, IFileStorageService fileStorageService, IConfiguration config, ILogger<StorageGrpcService> logger)
    {
        _fileStorageService = fileStorageService;
        _configuration = config;
        _logger = logger;
        _signatureService = signatureService;
    }
    public override async Task<CreatePresignedUrlResponse> CreatePresignedUrl(CreatePresignedUrlRequest request, ServerCallContext ctx)
    {
        var correlationId = request.CorrelationId;
        _logger.LogInformation(
            "[{CorrelationId}] gRPC: CreatePresignedUrl called for file {FileName} by user {UserId}",
            correlationId,
            request.FileName,
            request.UserId
        );
        try
        {
            if (string.IsNullOrWhiteSpace(request.FileName))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "File name is required"));
            }

            if (string.IsNullOrWhiteSpace(request.ContentType))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Content type is required"));
            }

            if (request.FileSizeBytes <= 0)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "File size must be greater than zero"));
            }
            var maxSizeBytes = _configuration.GetValue<int>("Storage:MaxFileSizeMB") * 1024 * 1024;
            var expiresInMinutes = _configuration.GetValue<int>("Storage:UrlExpiryMinutes");
            var expiresAt = DateTime.UtcNow.AddMinutes(expiresInMinutes);
            var allowedContentTypes = new List<string>
            {
                "image/jpeg",
                "image/png",
                "image/webp",
                "image/gif"
            };
            if (request.FileSizeBytes > maxSizeBytes)
            {
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    $"File size {request.FileSizeBytes} is more than {maxSizeBytes}"
                ));
            }
            if (!allowedContentTypes.Contains(request.ContentType, StringComparer.OrdinalIgnoreCase))
            {
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument,
                    $"only images are allowed. {request.ContentType} is not allowed"
                ));
            }
            var Signature = _signatureService.GenerateSignature(request.FileName, request.ContentType, request.FileSizeBytes, expiresAt, request.UserId);
            var metadata = new UploadMetadata
            {
                FileName = request.FileName,
                ContentType = request.ContentType,
                FileSizeBytes = request.FileSizeBytes,
                MaxSizeBytes = maxSizeBytes,
                ExpiresAt = expiresAt,
                Signature = Signature,
                UserId = request.UserId,
                AllowedContentTypes = allowedContentTypes
            };
            var token = await _fileStorageService.CreateUploadTokenAsync(metadata);
            var baseURL = _configuration["Storage:BaseUrl"];
            var uploadUrl = $"{baseURL}/upload/{token}";
            var response = new CreatePresignedUrlResponse
            {
                UploadToken = token,
                UploadUrl = uploadUrl,
                ExpiresAt = expiresAt.ToString("O"),
                MaxSizeBytes = maxSizeBytes,
                Signature = Signature,
            };
            response.AllowedContentTypes.AddRange(allowedContentTypes);
            _logger.LogInformation(
                "[{CorrelationId}] gRPC: Pre-signed URL created. Token: {Token}, Expires: {ExpiresAt}",
                correlationId,
                token,
                expiresAt
            );

            return response;

        }
        catch (System.Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] gRPC: Error creating pre-signed URL",
                correlationId
            );
            throw new RpcException(new Status(StatusCode.Internal, "Internal server error"));
            throw;
        }

    }
}