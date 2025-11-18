using Grpc.Core;
using StorageService.Protos;

namespace StorageService.Services;

public class StorageGrpcService : Storage.StorageBase
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IConfiguration _configuration;
    private readonly ISignatureService _signatureService;
    private readonly ILogger<StorageGrpcService> _logger;
    
    public StorageGrpcService(
        ISignatureService signatureService, 
        IFileStorageService fileStorageService, 
        IConfiguration config, 
        ILogger<StorageGrpcService> logger)
    {
        _fileStorageService = fileStorageService;
        _configuration = config;
        _logger = logger;
        _signatureService = signatureService;
    }
    
    public override async Task<CreatePresignedUrlResponse> CreatePresignedUrl(
        CreatePresignedUrlRequest request, 
        ServerCallContext ctx)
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
            
            var Signature = _signatureService.GenerateSignature(
                request.FileName, 
                request.ContentType, 
                request.FileSizeBytes, 
                expiresAt, 
                request.UserId);
                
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
        catch (RpcException)
        {
            throw; // Re-throw RPC exceptions as-is
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] gRPC: Error creating pre-signed URL",
                correlationId
            );
            throw new RpcException(new Status(StatusCode.Internal, "Internal server error"));
        }
    }
    
    public override async Task<ValidateImageResponse> ValidateImage(
        ValidateImageRequest request, 
        ServerCallContext ctx)
    {
        var correlationId = request.CorrelationId;
        _logger.LogInformation(
            "[{CorrelationId}] gRPC: ValidateImage called for image {ImageId} by user {UserId}",
            correlationId,
            request.ImageId,
            request.UserId
        );
        
        try
        {
            var exists = await _fileStorageService.ValidateImageExistsAsync(
                request.ImageId, 
                request.UserId);
                
            if (!exists)
            {
                _logger.LogWarning(
                    "[{CorrelationId}] Image {ImageId} not found or access denied",
                    correlationId,
                    request.ImageId
                );

                return new ValidateImageResponse
                {
                    Exists = false,
                    IsValid = false,
                    Message = "Image not found or access denied"
                };
            }
            
            var metadata = await _fileStorageService.GetImageMetadataAsync(request.ImageId);
            
            var response = new ValidateImageResponse
            {
                Exists = true,
                IsValid = true,
                Message = "Image is valid"
            };
            
            if (metadata != null)
            {
                // Explicitly create the protobuf ImageMetadata to avoid naming conflicts
                var protoMetadata = new Protos.ImageMetadata
                {
                    ImageId = metadata.ImageId ?? string.Empty,
                    FileName = metadata.FileName ?? string.Empty,
                    ContentType = metadata.ContentType ?? string.Empty,
                    FileSizeBytes = metadata.FileSizeBytes,
                    UploadedAt = metadata.UploadedAt.ToUniversalTime().ToString("O"),
                    UserId = metadata.UserId ?? string.Empty
                };
                response.Metadata = protoMetadata;
            }
            
            _logger.LogInformation(
                "[{CorrelationId}] gRPC: Image {ImageId} validated successfully",
                correlationId,
                request.ImageId
            );

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] gRPC: Error validating image {ImageId}",
                correlationId,
                request.ImageId
            );
            throw new RpcException(new Status(StatusCode.Internal, "Internal server error"));
        }
    }
    
    public override async Task<GetImageMetadataResponse> GetImageMetadata(
        GetImageMetadataRequest request,
        ServerCallContext context)
    {
        var correlationId = request.CorrelationId;
        
        _logger.LogInformation(
            "[{CorrelationId}] gRPC: GetImageMetadata called for image {ImageId}",
            correlationId,
            request.ImageId
        );

        try
        {
            var metadata = await _fileStorageService.GetImageMetadataAsync(request.ImageId);
            
            if (metadata == null)
            {
                return new GetImageMetadataResponse
                {
                    Found = false
                };
            }

            var response = new GetImageMetadataResponse
            {
                Found = true,
                Metadata = new Protos.ImageMetadata
                {
                    ImageId = metadata.ImageId ?? string.Empty,
                    FileName = metadata.FileName ?? string.Empty,
                    ContentType = metadata.ContentType ?? string.Empty,
                    FileSizeBytes = metadata.FileSizeBytes,
                    UploadedAt = metadata.UploadedAt.ToUniversalTime().ToString("O"),
                    UserId = metadata.UserId ?? string.Empty
                }
            };

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] gRPC: Error getting image metadata for {ImageId}",
                correlationId,
                request.ImageId
            );
            throw new RpcException(new Status(StatusCode.Internal, "Internal server error"));
        }
    }
}