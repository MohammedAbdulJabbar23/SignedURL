using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AppService.Services;
using System.Security.Claims;
using AppService.SignedURL.DTOs;

namespace AppService.Controllers;

[ApiController]
[Route("api")]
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

    [HttpPost("upload-url")]
    [Authorize]
    public async Task<IActionResult> GetUploadUrl([FromBody] UploadUrlRequest request)
    {
        var correlationId = HttpContext.TraceIdentifier;
        var userId = GetUserId();
        var username = GetUsername();

        var result = await _uploadService.CreateUploadUrlAsync(
            request,
            userId,
            username,
            correlationId
        );

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    private string GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "unknown";
    }

    private string GetUsername()
    {
        return User.Identity?.Name ?? "unknown";
    }
}