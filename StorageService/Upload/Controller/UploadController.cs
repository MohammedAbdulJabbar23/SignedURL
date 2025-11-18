using Microsoft.AspNetCore.Mvc;
using StorageService.Services;
using StorageService.Upload.Service;

namespace StorageService.Controllers;

[ApiController]
[Route("")]
public class UploadController : ControllerBase
{
    private readonly IUploadService _uploadService;
    private readonly ILogger<UploadController> _logger;

    public UploadController(
        IUploadService uploadService,
        ILogger<UploadController> logger)
    {
        _uploadService = uploadService;
        _logger = logger;
    }

    [HttpPut("upload/{token}")]
    public async Task<IActionResult> UploadFile(string token)
    {
        var correlationId = HttpContext.TraceIdentifier;
        var contentType = Request.ContentType ?? "";
        var contentLength = Request.ContentLength ?? 0;

        var result = await _uploadService.ProcessUploadAsync(
            token,
            Request.Body,
            contentType,
            contentLength,
            correlationId
        );

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    [HttpGet("images/{imageId}")]
    public async Task<IActionResult> GetImage(string imageId)
    {
        var correlationId = HttpContext.TraceIdentifier;

        var result = await _uploadService.GetImageAsync(imageId, correlationId);

        if (result.Success)
        {
            return File(result.Data!.Bytes, result.Data.ContentType);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
            ? NotFound(result)
            : StatusCode(500, result);
    }
}