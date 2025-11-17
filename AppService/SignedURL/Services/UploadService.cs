using AppService.Shared;
using AppService.SignedURL.DTOs;

namespace AppService.Services;

public interface IUploadService
{
    Task<ApiResponse<UploadUrlResponse>> CreateUploadUrlAsync(
        UploadUrlRequest request, 
        string userId, 
        string username, 
        string correlationId);
}

public class UploadService : IUploadService
{
    private readonly IStorageServiceClient _storageClient;
    private readonly ILogger<UploadService> _logger;
    
    private static readonly string[] AllowedContentTypes = 
    {
        "image/jpeg",
        "image/png", 
        "image/webp",
        "image/gif"
    };
    
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5MB

    public UploadService(
        IStorageServiceClient storageClient,
        ILogger<UploadService> logger)
    {
        _storageClient = storageClient;
        _logger = logger;
    }

    public async Task<ApiResponse<UploadUrlResponse>> CreateUploadUrlAsync(
        UploadUrlRequest request,
        string userId,
        string username,
        string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] Processing upload URL request for {Username} (UserId: {UserId}). File: {FileName}, Type: {ContentType}, Size: {FileSize} bytes",
            correlationId,
            username,
            userId,
            request.FileName,
            request.ContentType,
            request.FileSizeBytes
        );

        // Validate request
        var validationError = ValidateRequest(request);
        if (validationError != null)
        {
            _logger.LogWarning(
                "[{CorrelationId}] Validation failed for {Username}: {ValidationError}",
                correlationId,
                username,
                validationError
            );
            
            return ApiResponse<UploadUrlResponse>.Error(validationError);
        }

        try
        {
            var response = await _storageClient.CreatePresignedUrlAsync(
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                userId,
                correlationId
            );

            _logger.LogInformation(
                "[{CorrelationId}] Pre-signed URL created successfully for {Username}. Token: {Token}, Expires: {ExpiresAt}",
                correlationId,
                username,
                response.UploadToken,
                response.ExpiresAt
            );

            var data = new UploadUrlResponse
            {
                UploadUrl = response.UploadUrl,
                UploadToken = response.UploadToken,
                ExpiresAt = DateTime.Parse(response.ExpiresAt),
                MaxSizeBytes = response.MaxSizeBytes,
                AllowedContentTypes = response.AllowedContentTypes.ToList()
            };

            return ApiResponse<UploadUrlResponse>.Ok(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] Failed to create pre-signed URL for {Username}. File: {FileName}",
                correlationId,
                username,
                request.FileName
            );

            return ApiResponse<UploadUrlResponse>.Error("Failed to create upload URL");
        }
    }

    private string? ValidateRequest(UploadUrlRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            return "File name is required";
        }

        if (string.IsNullOrWhiteSpace(request.ContentType))
        {
            return "Content type is required";
        }

        if (request.FileSizeBytes <= 0)
        {
            return "File size must be greater than zero";
        }

        if (!AllowedContentTypes.Contains(request.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return $"Invalid content type '{request.ContentType}'. Allowed types: {string.Join(", ", AllowedContentTypes)}";
        }

        if (request.FileSizeBytes > MaxFileSizeBytes)
        {
            var maxSizeMB = MaxFileSizeBytes / 1024 / 1024;
            var requestedSizeMB = Math.Round(request.FileSizeBytes / 1024.0 / 1024.0, 2);
            return $"File size {requestedSizeMB}MB exceeds maximum allowed {maxSizeMB}MB";
        }

        return null; // Validation passed
    }
}

