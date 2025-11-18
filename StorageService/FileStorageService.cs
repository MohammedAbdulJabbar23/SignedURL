

using System.Collections.Concurrent;

namespace StorageService.Services;

public interface IFileStorageService
{
    Task<string> CreateUploadTokenAsync(UploadMetadata metadata);
    Task<UploadMetadata?> GetUploadMetadataAsync(string token);
    Task<string> SaveFileAsync(string token, Stream fileStream, string contentType);
    Task<ImageMetadata?> GetImageMetadataAsync(string imageId);
    Task<string?> GetImagePathAsync(string imageId);
    Task<bool> ValidateImageExistsAsync(string imageId, string userId);
}

public class FileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly long _maxFileSizeBytes;
    private readonly ILogger<FileStorageService> _logger;
    
    private readonly ConcurrentDictionary<string, UploadMetadata> _uploadTokens = new();
    private readonly ConcurrentDictionary<string, ImageMetadata> _images = new();

    public FileStorageService(IConfiguration configuration, ILogger<FileStorageService> logger)
    {
        _basePath = configuration["Storage:BasePath"] ?? "/uploads";
        _maxFileSizeBytes = configuration.GetValue<int>("Storage:MaxFileSizeMB") * 1024 * 1024;
        _logger = logger;

        Directory.CreateDirectory(_basePath);
        _logger.LogInformation("File storage created: {BasePath} with size {MaxSize}MB", 
            _basePath, _maxFileSizeBytes / 1024 / 1024);
    }

    public Task<string> CreateUploadTokenAsync(UploadMetadata metadata)
    {
        var token = GenerateToken();
        metadata.Token = token;
        metadata.CreatedAt = DateTime.UtcNow;
        
        _uploadTokens[token] = metadata;
        
        _logger.LogInformation(
            "Created upload token {Token} for file {FileName} by user {UserId}",
            token,
            metadata.FileName,
            metadata.UserId
        );

        return Task.FromResult(token);
    }

    public Task<UploadMetadata?> GetUploadMetadataAsync(string token)
    {
        _uploadTokens.TryGetValue(token, out var metadata);
        return Task.FromResult(metadata);
    }

    public async Task<string> SaveFileAsync(string token, Stream fileStream, string contentType)
    {
        var metadata = await GetUploadMetadataAsync(token);
        if (metadata == null)
        {
            throw new InvalidOperationException("Invalid upload token");
        }

        // Check expiration
        if (metadata.ExpiresAt < DateTime.UtcNow)
        {
            throw new InvalidOperationException("Upload token has expired");
        }

        if (!metadata.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Content type {contentType} is not allowed");
        }

        // Generate image ID
        var imageId = GenerateImageId();
        var extension = GetExtensionFromContentType(contentType);
        var fileName = $"{imageId}{extension}";
        var filePath = Path.Combine(_basePath, fileName);

        // Save file
        using (var fileStream2 = new FileStream(filePath, FileMode.Create, FileAccess.Write))
        {
            await fileStream.CopyToAsync(fileStream2);
        }

        var fileInfo = new FileInfo(filePath);
        
        if (fileInfo.Length > metadata.MaxSizeBytes)
        {
            File.Delete(filePath);
            throw new InvalidOperationException($"File size {fileInfo.Length} exceeds maximum {metadata.MaxSizeBytes}");
        }

        var imageMetadata = new ImageMetadata
        {
            ImageId = imageId,
            FileName = metadata.FileName,
            ContentType = contentType,
            FileSizeBytes = fileInfo.Length,
            UploadedAt = DateTime.UtcNow,
            UserId = metadata.UserId,
            FilePath = filePath
        };

        _images[imageId] = imageMetadata;

        // Remove used token
        _uploadTokens.TryRemove(token, out _);

        _logger.LogInformation(
            "File saved successfully. ImageId: {ImageId}, Size: {Size} bytes, User: {UserId}",
            imageId,
            fileInfo.Length,
            metadata.UserId
        );

        return imageId;
    }
    public async Task<bool> ValidateImageExistsAsync(string imageId, string userId)
    {
        var metadata = await GetImageMetadataAsync(imageId);
        if (metadata == null)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(userId) && metadata.UserId != userId)
        {
            _logger.LogWarning(
                "User {RequestUserId} attempted to access image {ImageId} owned by {OwnerUserId}",
                userId,
                imageId,
                metadata.UserId
            );
            return false;
        }

        return File.Exists(metadata.FilePath);
    }

    public Task<ImageMetadata?> GetImageMetadataAsync(string imageId)
    {
        _images.TryGetValue(imageId, out var metadata);
        return Task.FromResult(metadata);
    }

    public async Task<string?> GetImagePathAsync(string imageId)
    {
        var metadata = await GetImageMetadataAsync(imageId);
        return metadata?.FilePath;
    }

    private static string GenerateToken()
    {
        return $"tok_{Guid.NewGuid():N}";
    }

    private static string GenerateImageId()
    {
        return $"img_{Guid.NewGuid():N}";
    }

    private static string GetExtensionFromContentType(string contentType)
    {
        return contentType.ToLower() switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            _ => ".bin"
        };
    }
}