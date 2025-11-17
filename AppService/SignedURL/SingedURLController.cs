
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AppService.Services;
using System.Security.Claims;

namespace AppService.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class UploadController : ControllerBase
{
    private readonly IStorageServiceClient _storageClient;
    private readonly ILogger<UploadController> _logger;
    public UploadController(
        IStorageServiceClient storageClient,
        ILogger<UploadController> logger)
    {
        _storageClient = storageClient;
        _logger = logger;
    }

    [HttpPost("upload-url")]
    public async Task<IActionResult> GetUploadUrl([FromBody] UploadUrlRequest request)
    {
        var correlationId = HttpContext.TraceIdentifier;
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "unknown";
        var username = User.Identity?.Name ?? "unknown";

        _logger.LogInformation(
            "[{CorrelationId}] Upload URL requested by {Username} for file {FileName}",
            correlationId,
            username,
            request.FileName
        );
        // Validate request
        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            return BadRequest(new { error = "File name is required" });
        }

        if (string.IsNullOrWhiteSpace(request.ContentType))
        {
            return BadRequest(new { error = "Content type is required" });
        }

        if (request.FileSizeBytes <= 0)
        {
            return BadRequest(new { error = "File size must be greater than zero" });
        }

        // Validate content type
        var allowedContentTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
        if (!allowedContentTypes.Contains(request.ContentType.ToLower()))
        {
            return BadRequest(new
            {
                error = "Invalid content type",
                allowedTypes = allowedContentTypes
            });
        }

        // Validate file size (5MB limit)
        const long maxSizeBytes = 5 * 1024 * 1024;
        if (request.FileSizeBytes > maxSizeBytes)
        {
            return BadRequest(new
            {
                error = "File size exceeds maximum allowed",
                maxSizeBytes,
                requestedSizeBytes = request.FileSizeBytes
            });
        }

        try
        {
            // Call Storage Service via gRPC to create pre-signed URL
            var response = await _storageClient.CreatePresignedUrlAsync(
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                userId,
                correlationId
            );

            _logger.LogInformation(
                "[{CorrelationId}] Pre-signed URL created for {Username}. Token: {Token}",
                correlationId,
                username,
                response.UploadToken
            );

            return Ok(new UploadUrlResponse
            {
                UploadUrl = response.UploadUrl,
                UploadToken = response.UploadToken,
                ExpiresAt = DateTime.Parse(response.ExpiresAt),
                MaxSizeBytes = response.MaxSizeBytes,
                AllowedContentTypes = response.AllowedContentTypes.ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] Error creating pre-signed URL for {Username}",
                correlationId,
                username
            );
            return StatusCode(500, new { error = "Failed to create upload URL" });
        }
    }
}

public class UploadUrlRequest
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
}

public class UploadUrlResponse
{
    public string UploadUrl { get; set; } = string.Empty;
    public string UploadToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public long MaxSizeBytes { get; set; }
    public List<string> AllowedContentTypes { get; set; } = new();
}

