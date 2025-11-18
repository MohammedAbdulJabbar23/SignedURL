

using AppService.Shared;
using Microsoft.VisualBasic;
using StorageService.Services;
using StorageService.Upload.DTOs;

namespace StorageService.Upload.Service;

public interface IUploadService
{
    Task<ApiResponse<UploadResponse>> ProcessUploadAsync(string token, Stream fileStream, string contentType, long contentLength, string correlationId);
    Task<ApiResponse<ImageData>> GetImageAsync(string imageId, string correlationId);
}


public class UploadService : IUploadService
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ISignatureService _signatureService;
    private readonly ILogger<UploadService> _logger;
    public UploadService(
        IFileStorageService fileStorage,
        ISignatureService signatureService,
        ILogger<UploadService> logger)
    {
        _fileStorageService = fileStorage;
        _signatureService = signatureService;
        _logger = logger;
    }

    public Task<ApiResponse<ImageData>> GetImageAsync(string imageId, string correlationId)
    {
        throw new NotImplementedException();
    }

    public async Task<ApiResponse<UploadResponse>> ProcessUploadAsync(string token, Stream fileStream, string contentType, long contentLength, string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] Processing upload request for token {Token}",
            correlationId,
            token
        );
        try
        {
            var metadata = await _fileStorageService.GetUploadMetadataAsync(token);
            var validationError = ValidateUploadMetadata(metadata, token, correlationId);
            if (validationError != null)
            {
                return ApiResponse<UploadResponse>.Error(validationError);
            }
            if (metadata!.ExpiresAt < DateTime.UtcNow)
            {
                _logger.LogWarning(
                    "[{CorrelationId}] Upload token expired. Token: {Token}, Expired at: {ExpiresAt}",
                    correlationId,
                    token,
                    metadata.ExpiresAt
                );
                return ApiResponse<UploadResponse>.Error("Upload token has expired");
            }
            var isValidSignature = _signatureService.ValidateSignature(
                metadata.Signature,
                metadata.FileName,
                metadata.ContentType,
                metadata.FileSizeBytes,
                metadata.ExpiresAt,
                metadata.UserId
            );
            if (!isValidSignature)
            {
                _logger.LogWarning(
                    "[{CorrelationId}] Invalid signature for token {Token}",
                    correlationId,
                    token
                );
                return ApiResponse<UploadResponse>.Error("Invalid signature");
            }
            var contentTypeError = ValidateContentType(contentType, metadata.ContentType, correlationId);
            if (contentTypeError != null)
            {
                return ApiResponse<UploadResponse>.Error(contentTypeError);
            }
            var sizeError = ValidateFileSize(contentLength, metadata.MaxSizeBytes, correlationId);
            if (sizeError != null)
            {
                return ApiResponse<UploadResponse>.Error(sizeError);
            }
            var imageId = await _fileStorageService.SaveFileAsync(token, fileStream, contentType);

            _logger.LogInformation(
                "[{CorrelationId}] File uploaded successfully. ImageId: {ImageId}, Token: {Token}, Size: {Size} bytes",
                correlationId,
                imageId,
                token,
                contentLength
            );

            var response = new UploadResponse
            {
                ImageId = imageId,
                UploadedAt = DateTime.UtcNow,
                FileSizeBytes = contentLength
            };

            return ApiResponse<UploadResponse>.Ok(response);
        }
        catch (System.Exception ex)
        {

            _logger.LogError(
                    ex,
                    "[{CorrelationId}] Unexpected error processing upload for token {Token}",
                    correlationId,
                    token
            );
            return ApiResponse<UploadResponse>.Error("Internal server error occurred while processing upload");
        }
    }
    private string? ValidateUploadMetadata(UploadMetadata? metadata, string token, string correlationId)
    {
        if (metadata == null)
        {
            _logger.LogWarning(
                "[{CorrelationId}] Invalid or missing upload token: {Token}",
                correlationId,
                token
            );
            return "Invalid or expired upload token";
        }

        return null;
    }
    private string? ValidateContentType(string receivedContentType, string expectedContentType, string correlationId)
    {
        if (!string.Equals(receivedContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "[{CorrelationId}] Content-Type mismatch. Expected: {Expected}, Received: {Received}",
                correlationId,
                expectedContentType,
                receivedContentType
            );
            return $"Content-Type mismatch. Expected: {expectedContentType}, Received: {receivedContentType}";
        }

        return null;
    }

    private string? ValidateFileSize(long receivedSize, long maxSize, string correlationId)
    {
        if (receivedSize > maxSize)
        {
            _logger.LogWarning(
                "[{CorrelationId}] File size {Size} exceeds maximum {MaxSize}",
                correlationId,
                receivedSize,
                maxSize
            );
            return $"File size {receivedSize} bytes exceeds maximum {maxSize} bytes";
        }
        return null;
    }

}